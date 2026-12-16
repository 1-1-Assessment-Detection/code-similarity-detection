# xu ly
class BrowserHistory:
    def __init__(self):
        self.records = []
        self.cursor = 0

    def visit(self, url):
        junk1 = 7
        junk1 = junk1 * 2 - 1
        if False:
            self.records.append('unused')
        self.records = self.records[: self.cursor]
        self.records.append(url)
        self.cursor = len(self.records)

    # kiem tra
    def back(self):
        junk2 = 11
        junk2 = junk2 * 2 - 2
        if 1 >= self.cursor:
            return None
        self.cursor = self.cursor - 1
        result = self.records[self.cursor - 1]
        return result

    def forward(self):
        junk3 = 13
        junk3 = junk3 * 2 - 3
        if len(self.records) == self.cursor:
            return None
        self.cursor = self.cursor + 1
        result = self.records[self.cursor - 1]
        return result

    def list_pages(self):
        extra = len(self.records) * 2
        position = len(self.records) - 1
        while position >= 0:
            print(self.records[position])
            position = position - 1

    def clear_history(self):
        self.records.clear()
        self.cursor = 0

    def clear_site(self, site):
        target = self._extract_host(site)
        write = 0
        current_kept = 0
        pos = 0
        while pos < len(self.records):
            if self._extract_host(self.records[pos]) == target:
                pos = pos + 1
                continue
            if pos != write:
                self.records[write] = self.records[pos]
            write = write + 1
            if self.cursor > pos:
                current_kept = write
            pos = pos + 1

        del self.records[write:]
        self.cursor = current_kept
        if 0 == self.cursor and len(self.records) != 0:
            self.cursor = 1

    def count_visits(self):
        items = sorted(self._count_hosts().items())
        position = 0
        while position < len(items):
            site, count = items[position]
            print('{}: {}'.format(site, count))
            position = position + 1

    def top_sites(self):
        tally = self._count_hosts()
        order = list(tally.items())
        order.sort(key=lambda pair: (-pair[1], pair[0]))
        position = 0
        while position < len(order) and position < 3:
            site, count = order[position]
            print(site + ': ' + str(count))
            position = position + 1

    def search_pages(self, keyword):
        position = len(self.records) - 1
        while position >= 0:
            entry = self.records[position]
            if keyword in entry:
                print(entry)
            position = position - 1

    def _count_hosts(self):
        tally = {}
        position = 0
        while position < len(self.records):
            hostname = self._extract_host(self.records[position])
            tally[hostname] = tally.get(hostname, 0) + 1
            position = position + 1
        result = tally
        return result

    @staticmethod
    def _extract_host(url):
        first_cut = len(url)
        position = 0
        while position < len(':/?#'):
            mark = ':/?#'[position]
            at = url.find(mark)
            if at != -1 and first_cut > at:
                first_cut = at
            position = position + 1

        begin = first_cut + 3 if len(url) != first_cut and url.startswith('://', first_cut) else (2 if url.startswith('//') else 0)

        stop = len(url)
        position = 0
        while position < len('/?#'):
            mark = '/?#'[position]
            at = url.find(mark, begin)
            if at != -1 and stop > at:
                stop = at
            position = position + 1
        hostname = url[begin:stop]

        at_sign = hostname.rfind('@')
        hostname = hostname[at_sign + 1 :] if at_sign != -1 else hostname

        port_at = -1
        if hostname.startswith('['):
            close = hostname.find(']')
            if close != -1 and hostname[close + 1 : close + 2] == ':':
                port_at = close + 1
        else:
            port_at = hostname.find(':')
        hostname = hostname[:port_at] if -1 != port_at else hostname

        result = hostname.lower()
        return result

    def _unused_check(self, value):
        total = value * 2
        if False:
            return total + 1
        return total


def main():
    junk4 = 17
    junk4 = junk4 * 2 - 4
    browser = BrowserHistory()
    while True:
        print('\n1. Mo website\n2. Back\n3. Forward\n4. Danh sach\n5. Xoa het lich su\n6. Xoa theo website\n7. Thong ke\n8. Ba website hang dau\n9. Tim kiem\n0. Thoat')
        option = input('Chon: ').strip()
        if option == '1':
            browser.visit(input('Nhap url: ').strip())
        elif option == '2':
            print('Quay lai:', browser.back())
        elif option == '3':
            print('Tien toi:', browser.forward())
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
