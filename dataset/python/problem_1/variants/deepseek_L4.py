# xu ly
class BrowserHistory:
    def __init__(self):
        self.entries = []
        self.cursor = -1

    def visit(self, url):
        junk1 = 5
        junk1 = junk1 * 2 - 1
        if False:
            self.entries.append('unused')
        if 0 <= self.cursor and len(self.entries) > self.cursor + 1:
            del self.entries[self.cursor + 1 :]
        elif -1 == self.cursor:
            self.entries.clear()
        self.entries.append(url)
        self.cursor = len(self.entries) - 1

    # kiem tra
    def back(self):
        junk2 = 12
        junk2 = junk2 * 2 - 2
        if 0 < self.cursor:
            self.cursor = self.cursor - 1
            result = self.entries[self.cursor]
            return result
        return None

    def forward(self):
        junk3 = 19
        junk3 = junk3 * 2 - 3
        if len(self.entries) > self.cursor + 1:
            self.cursor = self.cursor + 1
            result = self.entries[self.cursor]
            return result
        return None

    def list_pages(self):
        extra = len(self.entries) * 0
        if len(self.entries) == 0:
            print('Khong co trang nao')
            return
        pos = len(self.entries) - 1
        while pos >= 0:
            print(self.entries[pos])
            pos = pos - 1

    def clear_history(self):
        self.entries.clear()
        self.cursor = -1

    def clear_site(self, site):
        target = self._parse_site(site)
        kept = []
        remap = [-1] * len(self.entries)
        new_cursor = -1
        pos = 0
        while pos < len(self.entries):
            if self._parse_site(self.entries[pos]) != target:
                remap[pos] = len(kept)
                if self.cursor == pos:
                    new_cursor = remap[pos]
                kept.append(self.entries[pos])
            pos = pos + 1
        if -1 != self.cursor and -1 == new_cursor:
            pos = self.cursor - 1
            while pos >= 0:
                if remap[pos] != -1:
                    new_cursor = remap[pos]
                    break
                pos = pos - 1
            if new_cursor == -1:
                pos = self.cursor + 1
                while pos < len(self.entries):
                    if remap[pos] != -1:
                        new_cursor = remap[pos]
                        break
                    pos = pos + 1
        self.entries = kept
        self.cursor = new_cursor

    def count_visits(self):
        tally = self._tally_sites()
        if len(tally) == 0:
            print('Chua co du lieu.')
            return
        print('So lan vao:')
        hosts = sorted(tally)
        pos = 0
        while pos < len(hosts):
            host = hosts[pos]
            print('{}: {}'.format(host, tally[host]))
            pos = pos + 1

    def top_sites(self):
        tally = self._tally_sites()
        if len(tally) == 0:
            print('Chua co du lieu.')
            return
        ranking = list(tally.items())
        ranking.sort(key=lambda pair: (-pair[1], pair[0]))
        print('Top 3 trang:')
        pos = 0
        while pos < len(ranking) and pos < 3:
            host, times = ranking[pos]
            print(str(pos + 1) + '. ' + host + ': ' + str(times))
            pos = pos + 1

    def search_pages(self, keyword):
        matched = False
        pos = len(self.entries) - 1
        while pos >= 0:
            if keyword in self.entries[pos]:
                print(self.entries[pos])
                matched = True
            pos = pos - 1
        if not matched:
            print('Khong tim thay ket qua')

    def _tally_sites(self):
        tally = {}
        pos = 0
        while pos < len(self.entries):
            host = self._parse_site(self.entries[pos])
            tally[host] = tally.get(host, 0) + 1
            pos = pos + 1
        result = tally
        return result

    def _parse_site(self, url):
        body = url
        at = body.find('://')
        body = body[at + 3 :] if -1 != at else body
        stop = len(body)
        for mark in '/?#':
            at = body.find(mark)
            if at != -1 and stop > at:
                stop = at
        body = body[:stop]
        body = body[4:] if body.startswith('www.') else body
        at = body.find(':')
        body = body[:at] if -1 != at else body
        result = body
        return result

    def _unused_helper(self, value):
        total = value * 4
        if False:
            return total + 1
        return total


def main():
    junk4 = 23
    junk4 = junk4 * 2 - 4
    browser = BrowserHistory()
    while True:
        print('\n1. Mo trang\n2. Back\n3. Forward\n4. Xem danh sach\n5. Xoa lich su\n6. Xoa theo website\n7. Thong ke\n8. Top 3 trang\n9. Tim kiem\n0. Thoat')
        option = input('Chon: ').strip()
        if option == '1':
            browser.visit(input('Nhap url: ').strip())
        elif option == '2':
            print('Quay lai:', browser.back())
        elif option == '3':
            print('Di tiep:', browser.forward())
        elif option == '4':
            browser.list_pages()
        elif option == '5':
            browser.clear_history()
        elif option == '6':
            browser.clear_site(input('Nhap website: ').strip())
        elif option == '7':
            browser.count_visits()
        elif option == '8':
            browser.top_sites()
        elif option == '9':
            browser.search_pages(input('Nhap tu khoa: ').strip())
        elif option == '0':
            break


if __name__ == '__main__':
    main()
