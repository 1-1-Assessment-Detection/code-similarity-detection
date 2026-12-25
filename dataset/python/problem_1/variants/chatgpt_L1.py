# xu ly
class BrowserHistory:
    def __init__(self):
        self.records = []
        self.cursor = 0

    def visit(self, url):
        self.records = self.records[: self.cursor]
        self.records.append(url)
        self.cursor = len(self.records)

    # kiem tra
    def back(self):
        if self.cursor <= 1:
            return None
        self.cursor -= 1
        return self.records[self.cursor - 1]

    def forward(self):
        if self.cursor == len(self.records):
            return None
        self.cursor += 1
        return self.records[self.cursor - 1]

    def list_pages(self):
        for page in reversed(self.records):
            print(page)

    def clear_history(self):
        self.records.clear()
        self.cursor = 0

    def clear_site(self, site):
        target = self._extract_host(site)
        write = 0
        current_kept = 0
        for pos in range(len(self.records)):
            if self._extract_host(self.records[pos]) == target:
                continue
            if write != pos:
                self.records[write] = self.records[pos]
            write += 1
            if pos < self.cursor:
                current_kept = write

        del self.records[write:]
        self.cursor = current_kept
        if self.cursor == 0 and self.records:
            self.cursor = 1

    def count_visits(self):
        for site, count in sorted(self._count_hosts().items()):
            print(f'{site}: {count}')

    def top_sites(self):
        tally = self._count_hosts()
        order = list(tally.items())
        order.sort(key=lambda pair: (-pair[1], pair[0]))
        for site, count in order[:3]:
            print(f'{site}: {count}')

    def search_pages(self, keyword):
        for entry in reversed(self.records):
            if keyword in entry:
                print(entry)

    @staticmethod
    def _extract_host(url):
        begin = 0
        first_cut = len(url)
        for mark in ':/?#':
            at = url.find(mark)
            if at != -1 and at < first_cut:
                first_cut = at

        if first_cut != len(url) and url.startswith('://', first_cut):
            begin = first_cut + 3
        elif url.startswith('//'):
            begin = 2

        stop = len(url)
        for mark in '/?#':
            at = url.find(mark, begin)
            if at != -1 and at < stop:
                stop = at
        hostname = url[begin:stop]

        at_sign = hostname.rfind('@')
        if at_sign != -1:
            hostname = hostname[at_sign + 1 :]

        port_at = -1
        if hostname.startswith('['):
            close = hostname.find(']')
            if close != -1 and hostname[close + 1 : close + 2] == ':':
                port_at = close + 1
        else:
            port_at = hostname.find(':')
        if port_at != -1:
            hostname = hostname[:port_at]

        return hostname.lower()

    def _count_hosts(self):
        tally = {}
        for entry in self.records:
            hostname = self._extract_host(entry)
            tally[hostname] = tally.get(hostname, 0) + 1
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
