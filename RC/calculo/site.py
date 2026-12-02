"""
Memoria de cálculo del cableado estructurado y del SITE (sección 4.4) — Book Tracker, Redes de Computadoras IFD-1020.

Calcula: nodos de datos por planta (TIA-568: al menos 2 salidas por área de trabajo), metros y cajas de cable
Cat 6A, paneles de parcheo, carga eléctrica y UPS, carga térmica y climatización, y el calibre del conductor de
unión (TBB) según la longitud (tabla de TIA-607).

Uso:  python site.py      (solo biblioteca estándar)
"""
import math

# ------------------------------------------------------------------ 1. Nodos (salidas de telecomunicaciones)
# (zona, áreas de trabajo, salidas por área, salidas sencillas extra, recorrido promedio TR->salida en m)
PLANTAS = {
    "Planta baja (TR 1A dentro del SITE)": [
        ("Operativa / Ventas: estaciones", 40, 2, 0),
        ("Operativa / Ventas: laptops de soporte con base", 4, 2, 0),
        ("Multifuncionales de Ventas", 0, 0, 4),
        ("Recepción / sala de exhibición: kioscos de invitados", 2, 2, 0),
        ("Puntos de acceso Wi-Fi (PoE+)", 0, 0, 3),
    ],
    "Planta alta (TR 2A)": [
        ("Finanzas / Activos: estaciones", 16, 2, 0),
        ("Impresoras y terminales de inventario", 0, 0, 4),
        ("Gestión de TI: estaciones", 6, 2, 0),
        ("Gestión de TI: consolas de monitoreo", 2, 2, 0),
        ("Sala de juntas", 2, 2, 0),
        ("Puntos de acceso Wi-Fi (PoE+)", 0, 0, 3),
    ],
}
RECORRIDO_PROMEDIO_M = {"Planta baja (TR 1A dentro del SITE)": 35, "Planta alta (TR 2A)": 30}
BAJADA_M = 3          # bajada vertical en muro / subida al plafón
HOLGURA = 0.10        # 10 % de holgura (curvas, reservas de servicio en TR)
CAJA_M = 305          # caja de cable de 1000 ft
PUERTOS_PANEL = 24

# ------------------------------------------------------------------ 2. Carga eléctrica del SITE (W típicos)
CARGAS_SITE = [
    ("Routers ISR 2911: Router-Borde, Router-Usuarios y Router-Servidores", 3, 100),
    ("Switch de distribución (Catalyst 2960-X de 24 puertos)", 2, 45),
    ("Switch de acceso PB, stack (Catalyst 2960-X de 48 puertos PoE+ + PoE de 3 AP y teléfonos)", 2, 150),
    ("Switch de acceso de servidores (Catalyst 2960-X de 24 puertos)", 1, 45),
    ("Servidor de BD SQL Server 2022 (2U)", 1, 450),
    ("Servidor de BD PostgreSQL 18 (2U)", 1, 450),
    ("Servidores 1U: SRV-INFRA, SRV-NGINX, SRV-APP", 3, 300),
    ("NAS de respaldos (2U)", 1, 200),
    ("Consola KVM 1U", 1, 30),
]
CARGAS_TR2A = [
    ("Switch de acceso PA (Catalyst 2960-X de 48 puertos PoE+ + PoE de 3 AP)", 1, 150),
    ("Media converter / ventilación del gabinete", 1, 50),
]
FP = 0.9              # factor de potencia de la carga
CRECIMIENTO = 0.25    # 25 % de crecimiento
AUTONOMIA_MIN = 15
EFICIENCIA_INVERSOR = 0.92

# ------------------------------------------------------------------ 3. Térmica
BTU_POR_W = 3.412
PERSONAS = 2
BTU_PERSONA = 400
ILUMINACION_W = 100
PERDIDAS_UPS = 0.08   # pérdidas de un UPS en línea

# ------------------------------------------------------------------ 4. TBB (TIA-607): longitud máxima (m) -> calibre
TABLA_TBB = [(4, "6 AWG"), (6, "4 AWG"), (8, "3 AWG"), (10, "2 AWG"), (13, "1 AWG"), (16, "1/0 AWG"), (20, "2/0 AWG"), (math.inf, "3/0 AWG")]
LONGITUD_TBB_M = 15   # TMGB (SITE, PB) -> TGB (TR 2A) por la canalización vertical


def nodos():
    total = {}
    for planta, zonas in PLANTAS.items():
        n = sum(wa * por + extra for _, wa, por, extra in zonas)
        prom = RECORRIDO_PROMEDIO_M[planta]
        metros = n * (prom + BAJADA_M) * (1 + HOLGURA)
        total[planta] = dict(salidas=n, metros=metros, cajas=math.ceil(metros / CAJA_M),
                             paneles=math.ceil(n / PUERTOS_PANEL), prom=prom)
    return total


def ups(cargas, autonomia=AUTONOMIA_MIN):
    w = sum(c * p for _, c, p in cargas)
    va = w / FP
    va_crec = va * (1 + CRECIMIENTO)
    wh = w * autonomia / 60 / EFICIENCIA_INVERSOR
    return w, va, va_crec, wh


def main():
    print("== Nodos de datos y cable Cat 6A ==")
    tot_s = tot_m = tot_c = 0
    for planta, d in nodos().items():
        print(f"{planta}: {d['salidas']} salidas, {d['metros']:.0f} m (prom. {d['prom']} m + {BAJADA_M} m, +{HOLGURA:.0%}),"
              f" {d['cajas']} cajas de {CAJA_M} m, {d['paneles']} paneles de {PUERTOS_PANEL} puertos")
        tot_s += d["salidas"]; tot_m += d["metros"]; tot_c += d["cajas"]
    print(f"TOTAL: {tot_s} salidas, {tot_m:.0f} m, {tot_c} cajas")

    print("\n== UPS del SITE ==")
    w, va, va_c, wh = ups(CARGAS_SITE)
    print(f"Carga {w} W -> {va:.0f} VA (FP {FP}) -> con {CRECIMIENTO:.0%} de crecimiento {va_c:.0f} VA;"
          f" energía para {AUTONOMIA_MIN} min: {wh:.0f} Wh -> UPS en línea (doble conversión) de 5 kVA / 4.5 kW con banco de baterías externo")
    w2, va2, va2_c, wh2 = ups(CARGAS_TR2A, 30)
    print(f"UPS TR 2A: {w2} W -> {va2_c:.0f} VA con crecimiento; 30 min: {wh2:.0f} Wh -> UPS interactivo de 1 kVA (2U, el menor tamaño comercial para rack)")

    print("\n== Carga térmica del SITE ==")
    btu_equipo = w * BTU_POR_W
    btu_ups = w * PERDIDAS_UPS * BTU_POR_W
    btu_otros = PERSONAS * BTU_PERSONA + ILUMINACION_W * BTU_POR_W
    total = btu_equipo + btu_ups + btu_otros
    print(f"Equipo {btu_equipo:.0f} + pérdidas UPS {btu_ups:.0f} + personas/iluminación {btu_otros:.0f} = {total:.0f} BTU/h"
          f" = {total / 12000:.2f} toneladas de refrigeración -> 2 equipos de 18,000 BTU/h en N+1")

    print("\n== Conductor de unión de telecomunicaciones (TBB) ==")
    calibre = next(c for lim, c in TABLA_TBB if LONGITUD_TBB_M <= lim)
    print(f"Longitud {LONGITUD_TBB_M} m -> {calibre} (cobre, aislado, verde)")


if __name__ == "__main__":
    main()
