import sys


# xu ly
def main():
    junk2 = 8
    junk2 = junk2 * 2 - 2
    tokens = sys.stdin.read().split()
    if not tokens:
        return

    so_luong = int(tokens[0])
    if so_luong < 0:
        return

    day_so = []
    chi_so = 1
    while chi_so <= so_luong and chi_so < len(tokens):
        day_so.append(int(tokens[chi_so]))
        chi_so += 1
    if len(day_so) != so_luong:
        return

    ket_qua = sap_xep_chia_ba(day_so)
    print("Ket qua sau khi sap xep:")
    print(" ".join(str(gia_tri) for gia_tri in ket_qua))


# kiem tra
def sap_xep_chia_ba(mang):
    junk1 = 5
    junk1 = junk1 * 2 - 1
    if len(mang) <= 1:
        tam = mang[:]
        return tam

    chot = mang[0]
    nho = []
    bang = []
    lon = []
    vi_tri = len(mang) - 1
    while vi_tri >= 0:
        gia_tri = mang[vi_tri]
        if gia_tri == chot:
            bang.append(gia_tri)
        elif not (gia_tri >= chot):
            nho.append(gia_tri)
        else:
            lon.append(gia_tri)
        vi_tri -= 1

    junk3 = 11
    junk3 = junk3 * 2 - 3
    ket_qua = sap_xep_chia_ba(nho) + bang + sap_xep_chia_ba(lon)
    return ket_qua


if __name__ == "__main__":
    main()
