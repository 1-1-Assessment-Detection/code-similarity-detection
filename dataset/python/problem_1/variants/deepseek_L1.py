# xu ly
class BrowserHistory:
    def __init__(self):
        self.entries = []
        self.cursor = -1

    def visit(self, url):
        if self.cursor >= 0 and self.cursor + 1 < len(self.entries):
            del self.entries[self.cursor + 1 :]
        elif self.cursor == -1:
            self.entries.clear()
        self.entries.append(url)
        self.cursor = len(self.entries) - 1

    # kiem tra
    def back(self):
        if self.cursor > 0:
            self.cursor -= 1
            return self.entries[self.cursor]
        return None

    def forward(self):
        if self.cursor + 1 < len(self.entries):
            self.cursor += 1
            return self.entries[self.cursor]
        return None

    def list_pages(self):
        if not self.entries:
            print('Lich su rong')
            return
        for pos in range(len(self.entries) - 1, -1, -1):
            print(self.entries[pos])

    def clear_history(self):
        self.entries.clear()
        self.cursor = -1

    def clear_site(self, site):
        target = self._parse_site(site)
        kept = []
        remap = [-1] * len(self.entries)
        new_cursor = -1
        for pos in range(len(self.entries)):
            if self._parse_site(self.entries[pos]) != target:
                remap[pos] = len(kept)
                if pos == self.cursor:
                    new_cursor = remap[pos]
                kept.append(self.entries[pos])
        if self.cursor != -1 and new_cursor == -1:
            for pos in range(self.cursor - 1, -1, -1):
                if remap[pos] != -1:
                    new_cursor = remap[pos]
                    break
            if new_cursor == -1:
                for pos in range(self.cursor + 1, len(self.entries)):
                    if remap[pos] != -1:
                        new_cursor = remap[pos]
                        break
        self.entries = kept
        self.cursor = new_cursor

    def count_visits(self):
        tally = self._tally_sites()
        if not tally:
            print('Chua co du lieu')
            return
        print('Thong ke so lan vao:')
        for host in sorted(tally):
            print(f'{host}: {tally[host]}')

    def top_sites(self):
        tally = self._tally_sites()
        if not tally:
            print('Chua co du lieu')
            return
        ranking = list(tally.items())
        ranking.sort(key=lambda pair: (-pair[1], pair[0]))
        print('Top 3 website:')
        for order, (host, times) in enumerate(ranking[:3], start=1):
            print(f'{order}. {host}: {times}')

    def search_pages(self, keyword):
        matched = False
        for pos in range(len(self.entries) - 1, -1, -1):
            if keyword in self.entries[pos]:
                print(self.entries[pos])
                matched = True
        if not matched:
            print('Khong tim thay')

    def _parse_site(self, url):
        body = url
        at = body.find('://')
        if at != -1:
            body = body[at + 3 :]
        stop = len(body)
        for mark in '/?#':
            at = body.find(mark)
            if at != -1 and at < stop:
                stop = at
        body = body[:stop]
        if body.startswith('www.'):
            body = body[4:]
        at = body.find(':')
        if at != -1:
            body = body[:at]
        return body

    def _tally_sites(self):
        tally = {}
        for link in self.entries:
            host = self._parse_site(link)
            tally[host] = tally.get(host, 0) + 1
        return tally


def main():
    browser = BrowserHistory()
    while True:
        print('\n1. Vao website\n2. Back\n3. Forward\n4. Liet ke\n5. Xoa lich su\n6. Xoa theo website\n7. Thong ke\n8. Top 3 website\n9. Tim kiem\n0. Thoat')
        option = input('Chon: ').strip()
        if option == '1':
            browser.visit(input('Nhap url: ').strip())
        elif option == '2':
            print('Back:', browser.back())
        elif option == '3':
            print('Forward:', browser.forward())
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
