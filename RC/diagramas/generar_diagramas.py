import sys
import matplotlib
matplotlib.use("Agg")
import matplotlib.pyplot as plt
from matplotlib.patches import Rectangle, FancyBboxPatch

OUT = sys.argv[1]
NAVY = "#14264A"; INK = "#1E2128"; MUTED = "#6E7480"; GRID = "#D9DCE3"
C = {"ventas": "#3B82F6", "inv": "#F59E0B", "fin": "#10966E", "ti": "#8B5CF6", "bd": "#DC2626", "dmz": "#EA580C",
     "mgmt": "#64748B", "lo": "#0EA5E9", "p2p": "#94A3B8", "libre": "#E5E7EB"}
plt.rcParams.update({"font.family": "DejaVu Sans", "font.size": 9})


# ------------------------------------------------------------------ RC03 plano de cableado
def plano():
    fig, axes = plt.subplots(1, 2, figsize=(15, 6.6))
    for ax, titulo in zip(axes, ["Planta baja (nivel 1) · 30 m × 20 m", "Planta alta (nivel 2) · 30 m × 20 m"]):
        ax.add_patch(Rectangle((0, 0), 30, 20, fill=False, lw=2.2, ec=INK))
        ax.set_xlim(-1, 31); ax.set_ylim(-2.6, 21.5); ax.set_aspect("equal"); ax.axis("off")
        ax.set_title(titulo, fontsize=12, color=NAVY, fontweight="bold")

    def sala(ax, x, y, w, h, txt, col, alpha=0.12):
        ax.add_patch(Rectangle((x, y), w, h, fc=col, alpha=alpha, ec=col, lw=1.2))
        ax.text(x + w / 2, y + h - 0.6, txt, ha="center", va="top", fontsize=8.5, color=INK, fontweight="bold")

    def salidas(ax, x0, y0, cols, rows, dx, dy, col):
        for i in range(cols):
            for j in range(rows):
                ax.plot(x0 + i * dx, y0 + j * dy, marker="s", ms=3.2, color=col)

    def ap(ax, x, y):
        ax.plot(x, y, marker="o", ms=9, mfc="white", mec=C["inv"], mew=2)
        ax.text(x, y - 0.9, "AP", ha="center", fontsize=7, color=C["inv"])

    # Planta baja
    ax = axes[0]
    sala(ax, 0, 0, 4.0, 3.5, "SITE\n(ER + TR 1A)\n14 m²", C["bd"], 0.18)
    sala(ax, 4.5, 0, 25.5, 13.5, "Área Operativa / Ventas · 44 áreas de trabajo (88 salidas) + 4 multifuncionales", C["ventas"])
    sala(ax, 0, 14, 14, 6, "Recepción / sala de exhibición (invitados)", C["inv"])
    sala(ax, 14.5, 14, 15.5, 6, "Circulación · sanitarios · escalera", MUTED, 0.06)
    salidas(ax, 6, 1.5, 11, 4, 2.2, 2.6, C["ventas"])
    salidas(ax, 2, 16, 2, 1, 3, 1, C["inv"])
    for p in [(10, 7), (22, 7), (7, 17)]:
        ap(ax, *p)
    # charola principal
    ax.plot([4, 29], [11.8, 11.8], color=NAVY, lw=4, alpha=0.55)
    for x in [8, 13, 18, 23, 28]:
        ax.plot([x, x], [11.8, 0.8], color=NAVY, lw=1.6, alpha=0.35)
    ax.plot([2, 2, 4], [3.5, 11.8, 11.8], color=NAVY, lw=4, alpha=0.55)
    ax.annotate("Charola tipo malla 300 × 54 mm\nsobre plafón (TIA-569)", xy=(16, 11.8), xytext=(15, 9.4), fontsize=7.5,
                color=NAVY, arrowprops=dict(arrowstyle="->", color=NAVY))
    ax.plot(3.4, 0.6, marker="^", ms=10, color=NAVY)
    ax.text(2.0, -1.0, "▲ Ducto vertical del backbone", ha="center", fontsize=7, color=NAVY)

    # Planta alta
    ax = axes[1]
    sala(ax, 0, 0, 3.0, 2.8, "TR 2A\n8.4 m²", C["bd"], 0.18)
    sala(ax, 3.5, 0, 15, 11, "Finanzas / Activos · 16 áreas de trabajo\n(32 salidas) + 4 impresoras/terminales", C["fin"])
    sala(ax, 19, 0, 11, 11, "Gestión de TI · 8 áreas\nde trabajo (16 salidas)", C["ti"])
    sala(ax, 0, 11.5, 10, 8.5, "Sala de juntas (4 salidas)", MUTED, 0.08)
    sala(ax, 10.5, 11.5, 19.5, 8.5, "Circulación · archivo · escalera", MUTED, 0.05)
    salidas(ax, 5, 1.5, 6, 3, 2.3, 2.8, C["fin"])
    salidas(ax, 21, 1.5, 4, 2, 2.3, 3.0, C["ti"])
    salidas(ax, 3, 14, 2, 1, 3, 1, MUTED)
    for p in [(10, 6), (24, 8), (5, 17)]:
        ap(ax, *p)
    ax.plot([3, 29], [10.2, 10.2], color=NAVY, lw=4, alpha=0.55)
    for x in [7, 12, 17, 22, 27]:
        ax.plot([x, x], [10.2, 0.8], color=NAVY, lw=1.6, alpha=0.35)
    ax.plot(2.5, 0.5, marker="^", ms=10, color=NAVY)
    ax.text(2.0, -1.0, "▲ Ducto vertical del backbone", ha="center", fontsize=7, color=NAVY)

    leg = [plt.Line2D([], [], marker="s", ls="", color=INK, ms=5, label="Salida de telecomunicaciones (2 por área de trabajo, Cat 6A)"),
           plt.Line2D([], [], marker="o", ls="", mfc="white", mec=C["inv"], mew=2, ms=8, label="Punto de acceso Wi-Fi (PoE+)"),
           plt.Line2D([], [], color=NAVY, lw=4, alpha=0.55, label="Charola principal / ramales"),
           plt.Line2D([], [], marker="^", ls="", color=NAVY, ms=9, label="Backbone: 2 cables de fibra OM4 de 12 hilos + 2 Cat 6A (SITE ↔ TR 2A)")]
    fig.legend(handles=leg, loc="lower center", ncol=2, frameon=False, fontsize=8.5)
    fig.suptitle("RC03 · Distribución física del cableado estructurado (TIA-568 / TIA-569) — Book Tracker", fontsize=13,
                 color=NAVY, fontweight="bold")
    fig.tight_layout(rect=(0, 0.07, 1, 0.95))
    fig.savefig(f"{OUT}/RC03_Plano_Cableado_Estructurado.png", dpi=150)


# ------------------------------------------------------------------ RC04 elevación de racks
def racks():
    rack_a = [  # (U inicio desde abajo, alto, etiqueta, color)
        (41, 1, "Panel de fibra 24 LC (backbone OM4 a TR 2A)", C["lo"]),
        (40, 1, "Organizador horizontal", GRID),
        (39, 1, "Router-Borde · ISR 4331", NAVY),
        (38, 1, "Switch-Nucleo-01 · C9500-16X", NAVY),
        (37, 1, "Switch-Nucleo-02 · C9500-16X", NAVY),
        (36, 1, "Organizador horizontal", GRID),
        (35, 1, "Switch-Distribucion-01 · C9300X-12Y", "#1D4ED8"),
        (34, 1, "Switch-Distribucion-02 · C9300X-12Y", "#1D4ED8"),
        (33, 1, "Organizador horizontal", GRID),
        (32, 1, "Switch-Acceso-01/03 (stack 1) · C9200L-48P-4X", C["ventas"]),
        (31, 1, "Switch-Acceso-01/03 (stack 2) · C9200L-48P-4X", C["ventas"]),
        (30, 1, "Organizador horizontal", GRID),
        (29, 1, "Patch panel 1A-A · Cat 6A 24p", "#9CA3AF"),
        (28, 1, "Organizador horizontal", GRID),
        (27, 1, "Patch panel 1A-B · Cat 6A 24p", "#9CA3AF"),
        (26, 1, "Organizador horizontal", GRID),
        (25, 1, "Patch panel 1A-C · Cat 6A 24p", "#9CA3AF"),
        (24, 1, "Organizador horizontal", GRID),
        (23, 1, "Patch panel 1A-D · Cat 6A 24p", "#9CA3AF"),
        (22, 1, "Organizador horizontal", GRID),
        (21, 1, "Patch panel 1A-E · Cat 6A 24p", "#9CA3AF"),
        (20, 1, "Organizador horizontal", GRID),
        (2, 1, "PDU con medición (A)", "#475569"),
    ]
    rack_b = [
        (41, 1, "Switch-Acceso-04 · C9200L-24T-4X", C["dmz"]),
        (40, 1, "Patch panel 1A-F · Cat 6A 24p (servidores)", "#9CA3AF"),
        (39, 1, "Organizador horizontal", GRID),
        (38, 1, "Consola KVM 1U", "#475569"),
        (36, 2, "SRV-SQLSERVER · SQL Server 2022 (2U)", C["bd"]),
        (34, 2, "SRV-POSTGRES · PostgreSQL 18 (2U)", C["bd"]),
        (33, 1, "SRV-INFRA · DNS / Syslog / NTP", C["bd"]),
        (32, 1, "SRV-NGINX · proxy inverso TLS", C["dmz"]),
        (31, 1, "SRV-APP · ASP.NET Core (Kestrel)", C["dmz"]),
        (29, 2, "NAS de respaldos (2U)", "#0F766E"),
        (8, 1, "PDU con medición (B)", "#475569"),
        (5, 3, "UPS en línea 5 kVA / 4.5 kW (3U)", "#B45309"),
        (2, 3, "Banco de baterías externo (3U)", "#92400E"),
    ]
    fig, axes = plt.subplots(1, 2, figsize=(13, 10))
    for ax, datos, titulo in zip(axes, [rack_a, rack_b], ["Rack A · Comunicaciones (42U, 800 × 1000 mm)", "Rack B · Servidores y energía (42U, 800 × 1000 mm)"]):
        ax.add_patch(Rectangle((0, 0), 10, 42, fc="#F8FAFC", ec=INK, lw=2))
        for u in range(42):
            ax.plot([0, 0.6], [u, u], color=GRID, lw=0.6)
            ax.text(-0.3, u + 0.5, str(u + 1), ha="right", va="center", fontsize=6.3, color=MUTED)
        usado = 0
        for u, h, txt, col in datos:
            ax.add_patch(FancyBboxPatch((0.8, u - 1 + 0.08), 8.4, h - 0.16, boxstyle="round,pad=0.02,rounding_size=0.12",
                                        fc=col, ec="white", lw=0.8, alpha=0.92 if col != GRID else 0.7))
            ax.text(5, u - 1 + h / 2, txt, ha="center", va="center", fontsize=7.2,
                    color="white" if col not in (GRID, "#9CA3AF") else INK)
            usado += h
        ax.text(5, -1.3, f"Ocupación: {usado} U de 42 · {42 - usado} U libres para crecimiento", ha="center", fontsize=8.5, color=NAVY)
        ax.set_xlim(-1.5, 10.5); ax.set_ylim(-2.2, 43); ax.axis("off")
        ax.set_title(titulo, fontsize=11.5, color=NAVY, fontweight="bold")
    fig.suptitle("RC04 · Elevación de racks del SITE (TR 1A / cuarto de equipos)", fontsize=13, color=NAVY, fontweight="bold")
    fig.tight_layout(rect=(0, 0, 1, 0.96))
    fig.savefig(f"{OUT}/RC04_Elevacion_Racks_SITE.png", dpi=150)


# ------------------------------------------------------------------ RC05 mapa VLSM del /24
def mapa():
    bloques = [(0, 64, "Ventas\n.0/26", C["ventas"]), (64, 64, "Invitados\n.64/26", C["inv"]), (128, 32, "Finanzas\n.128/27", C["fin"]),
               (160, 16, "TI\n/28", C["ti"]), (176, 16, "BD\n/28", C["bd"]), (192, 8, "DMZ", C["dmz"]), (200, 8, "G99", C["mgmt"]),
               (208, 8, "G98", C["mgmt"]), (216, 8, "Lo", C["lo"])]
    bloques += [(224 + 4 * i, 4, "", C["p2p"]) for i in range(7)] + [(252, 4, "", C["libre"])]
    fig, ax = plt.subplots(figsize=(15, 3.6))
    for ini, tam, txt, col in bloques:
        ax.add_patch(Rectangle((ini, 0), tam, 1, fc=col, ec="white", lw=1.5))
        if txt:
            ax.text(ini + tam / 2, 0.5, txt, ha="center", va="center", fontsize=8.5 if tam >= 16 else 7, color="white", fontweight="bold")
    for x in [0, 64, 128, 160, 176, 192, 200, 208, 216, 224, 252]:
        ax.text(x, -0.12, f".{x}", ha="center", va="top", fontsize=7.5, color=MUTED)
    ax.plot([224, 224, 252, 252], [1.08, 1.18, 1.18, 1.08], color=INK, lw=1)
    ax.text(238, 1.25, "7 enlaces /30 (.224 – .251)", ha="center", va="bottom", fontsize=8, color=INK)
    ax.annotate("Libre .252/30", xy=(254, 1.02), xytext=(258, 1.6), fontsize=8, ha="center", color=INK,
                arrowprops=dict(arrowstyle="->", color=INK))
    ax.set_xlim(-2, 262); ax.set_ylim(-0.5, 1.9); ax.axis("off")
    ax.set_title("RC05 · Asignación VLSM del bloque 192.168.10.0/24 (de mayor a menor, sin traslapes) — 252 de 256 direcciones usadas",
                 fontsize=12, color=NAVY, fontweight="bold")
    fig.tight_layout()
    fig.savefig(f"{OUT}/RC05_Mapa_VLSM.png", dpi=150)


plano(); racks(); mapa()
print("ok")
