"""
Memoria de cálculo VLSM/CIDR de la red corporativa Book Tracker (Redes de Computadoras, IFD-1020).

Reproduce paso a paso el plan de direccionamiento de la sección 4.3:
  1. Hosts requeridos = ceil(hosts actuales x 1.20 de crecimiento) + 1 dirección para el gateway.
  2. Bits de host h = el menor entero con 2^h - 2 >= hosts requeridos; prefijo = 32 - h.
  3. Las subredes se asignan de mayor a menor dentro de 192.168.10.0/24, una tras otra, sin huecos.
  4. Se verifica que no haya traslapes, que todo quede dentro del bloque y que el gateway sea la primera IP útil.

Uso:  python vlsm.py            (imprime la tabla en Markdown)
      python vlsm.py --csv      (la imprime en CSV)
Solo usa la biblioteca estándar de Python 3.
"""
import ipaddress
import math
import sys

BLOQUE = ipaddress.ip_network("192.168.10.0/24")
CRECIMIENTO = 0.20

# (nombre, VLAN, hosts actuales, aplica crecimiento, lleva gateway, descripción)
REQUISITOS = [
    ("Operativa / Ventas", 10, 48, True, True, "40 estaciones, 4 multifuncionales y 4 laptops de soporte"),
    ("Red de Invitados", 50, 45, True, True, "Visitantes y alumnos por Wi-Fi (sala de exhibición y recepción)"),
    ("Finanzas / Activos", 20, 20, True, True, "16 estaciones, 2 impresoras y 2 terminales de inventario"),
    ("Gestión de TI", 40, 8, True, True, "6 estaciones de administradores y 2 consolas de monitoreo"),
    ("Granja de Servidores (SITE)", 30, 6, True, True, "SQL Server 2022, PostgreSQL 18, DNS, respaldos, monitoreo y almacenamiento"),
    ("DMZ (Web / Aplicación)", 60, 3, True, True, "Nginx (proxy inverso TLS), ASP.NET Core (Kestrel) y un nodo futuro"),
    ("Gestión de red – bloque usuarios", 99, 3, True, True, "IP de administración de los 3 switches de acceso de usuarios"),
    ("Gestión de red – bloque servidores", 98, 1, True, True, "IP de administración del switch de acceso de servidores"),
    ("Loopbacks de equipos de capa 3", None, 5, False, False, "Router-ID OSPF y gestión: borde, 2 de núcleo y 2 de distribución (/32 cada una)"),
]

# Enlaces punto a punto enrutados (/30): extremo A, extremo B
ENLACES = [
    ("Router-Borde G0/1", "Switch-Nucleo-01 Fa0/1"),
    ("Router-Borde G0/2", "Switch-Nucleo-02 Fa0/1"),
    ("Switch-Nucleo-01 Fa0/2", "Switch-Nucleo-02 Fa0/2"),
    ("Switch-Nucleo-01 Fa0/3", "Switch-Distribucion-01 Fa0/1"),
    ("Switch-Nucleo-01 Fa0/4", "Switch-Distribucion-02 Fa0/1"),
    ("Switch-Nucleo-02 Fa0/3", "Switch-Distribucion-01 Fa0/2"),
    ("Switch-Nucleo-02 Fa0/4", "Switch-Distribucion-02 Fa0/2"),
]


def requeridos(hosts, crece, gw):
    total = math.ceil(hosts * (1 + CRECIMIENTO)) if crece else hosts
    return total + (1 if gw else 0)


def prefijo_para(direcciones_utiles, es_loopbacks=False):
    if es_loopbacks:
        # Bloque que agrupa varias /32: basta con que quepan todas las direcciones
        h = max(0, math.ceil(math.log2(direcciones_utiles)))
        return 32 - h
    h = 2
    while 2 ** h - 2 < direcciones_utiles:
        h += 1
    return 32 - h


def calcular():
    filas = []
    for nombre, vlan, hosts, crece, gw, desc in REQUISITOS:
        req = requeridos(hosts, crece, gw)
        pref = prefijo_para(req, es_loopbacks=vlan is None)
        filas.append(dict(nombre=nombre, vlan=vlan, hosts=hosts, req=req, prefijo=pref, desc=desc, tipo="lan" if vlan else "loop"))
    for a, b in ENLACES:
        filas.append(dict(nombre=f"Enlace {a} ↔ {b}", vlan=None, hosts=2, req=2, prefijo=30, desc="Enlace enrutado punto a punto (OSPF área 0)", tipo="p2p"))

    # VLSM: de mayor a menor bloque (orden estable para empates)
    orden = sorted(range(len(filas)), key=lambda i: (filas[i]["prefijo"], i))
    siguiente = int(BLOQUE.network_address)
    for i in orden:
        f = filas[i]
        red = ipaddress.ip_network((siguiente, f["prefijo"]))
        f["red"] = red
        siguiente = int(red.broadcast_address) + 1
    asignadas = [filas[i] for i in orden]

    # Verificaciones
    redes = [f["red"] for f in asignadas]
    for f in asignadas:
        assert f["red"].subnet_of(BLOQUE), f"{f['nombre']} queda fuera de {BLOQUE}"
    for i, a in enumerate(redes):
        for b in redes[i + 1:]:
            assert not a.overlaps(b), f"Traslape entre {a} y {b}"
    usado = sum(r.num_addresses for r in redes)
    return asignadas, usado


def detalle(f):
    red = f["red"]
    if f["tipo"] == "loop":
        hosts = list(red.hosts()) if red.prefixlen < 31 else [red.network_address]
        ips = [ipaddress.ip_address(int(red.network_address) + k) for k in range(1, 6)]
        return dict(mascara="255.255.255.255 (/32 c/u)", primera=str(ips[0]), ultima=str(ips[-1]), broadcast="— (cada loopback es /32)", gateway="—", utiles=f"{len(ips)} de {red.num_addresses}")
    hosts = list(red.hosts())
    gw = str(hosts[0]) if f["tipo"] == "lan" else "—"
    return dict(mascara=str(red.netmask), primera=str(hosts[0]), ultima=str(hosts[-1]), broadcast=str(red.broadcast_address), gateway=gw, utiles=str(len(hosts)))


def main():
    asignadas, usado = calcular()
    csv = "--csv" in sys.argv
    if csv:
        print("subred,vlan,hosts_actuales,requeridos,red,prefijo,mascara,primera_util,ultima_util,broadcast,gateway,utiles")
    else:
        print(f"Bloque asignado: {BLOQUE}  ({BLOQUE.num_addresses} direcciones)\n")
        print("| # | Subred | VLAN | Hosts actuales | Requeridos (+20 % +GW) | Red / CIDR | Máscara | Primera útil | Última útil | Broadcast | Gateway | Útiles |")
        print("|---|---|---|---|---|---|---|---|---|---|---|---|")
    for n, f in enumerate(asignadas, 1):
        d = detalle(f)
        vlan = str(f["vlan"]) if f["vlan"] else "—"
        if csv:
            print(",".join([f'"{f["nombre"]}"', vlan, str(f["hosts"]), str(f["req"]), str(f["red"].network_address), f"/{f['prefijo']}", d["mascara"], d["primera"], d["ultima"], d["broadcast"], d["gateway"], d["utiles"]]))
        else:
            print(f"| {n} | {f['nombre']} | {vlan} | {f['hosts']} | {f['req']} | {f['red']} | {d['mascara']} | {d['primera']} | {d['ultima']} | {d['broadcast']} | {d['gateway']} | {d['utiles']} |")
    if not csv:
        libres = BLOQUE.num_addresses - usado
        print(f"\nDirecciones asignadas: {usado} de {BLOQUE.num_addresses} ({usado / BLOQUE.num_addresses:.1%}); libres: {libres}.")
        print("Verificación: todas las subredes caben en el bloque, sin traslapes y con el gateway en la primera IP útil.")


if __name__ == "__main__":
    main()
