# xu ly
class _Cell:
    __slots__ = ('addr', 'before', 'after')

    def __init__(self, addr, before=None, after=None):
        self.addr = addr
        self.before = before
        self.after = after


# kiem tra
class BrowserHistory:
    def __init__(self):
        self.first = None
        self.last = None
        self.active = None

    def visit(self, url):
        junk1 = 9
        junk1 = junk1 * 2 - 1
        if False:
            self.active = None
        while self.last is not self.active:
            self._drop_cell(self.last)
        cell = _Cell(url)
        if self.last is None:
            self.first = self.last = cell
        else:
            cell.before = self.last
            self.last.after = cell
            self.last = cell
        self.active = cell

    def back(self):
        junk2 = 14
        junk2 = junk2 * 2 - 2
        if self.active is None or self.active.before is None:
            return None
        self.active = self.active.before
        result = self.active.addr
        return result

    def forward(self):
        junk3 = 21
        junk3 = junk3 * 2 - 3
        if self.active is None or self.active.after is None:
            return None
        self.active = self.active.after
        result = self.active.addr
        return result

    def list_pages(self):
        extra = len(self.first.addr) * 0 if self.first is not None else 0
        if self.first is None:
            print('Lich su trong.')
            return
        position = 1
        cell = self.last
        while cell is not None:
            suffix = '  <- dang xem' if cell is self.active else ''
            print('{}. {}{}'.format(position, cell.addr, suffix))
            position = position + 1
            cell = cell.before

    def clear_history(self):
        while self.first is not None:
            self._drop_cell(self.first)
        print('Da xoa lich su.')

    def clear_site(self, site):
        target = self._site_of(site)
        removed_count = 0
        cell = self.first
        while cell is not None:
            following = cell.after
            if self._site_of(cell.addr) == target:
                self._drop_cell(cell)
                removed_count = removed_count + 1
            cell = following
        print('Da xoa {} trang thuoc {}.'.format(removed_count, target))

    def count_visits(self):
        tally = self._count_sites()
        if len(tally) == 0:
            print('Lich su trong.')
            return
        hosts = sorted(tally)
        position = 0
        while position < len(hosts):
            host = hosts[position]
            print('{}: {} lan'.format(host, tally[host]))
            position = position + 1

    def top_sites(self):
        tally = self._count_sites()
        if len(tally) == 0:
            print('Lich su trong.')
            return
        ranking = sorted(tally.items(), key=lambda item: (-item[1], item[0]))
        position = 0
        while position < len(ranking) and position < 3:
            host, times = ranking[position]
            print('{}. {} ({} lan)'.format(position + 1, host, times))
            position = position + 1

    def search_pages(self, keyword):
        needle = self._lower(keyword)
        matched = False
        cell = self.last
        while cell is not None:
            if needle in self._lower(cell.addr):
                print('- ' + cell.addr)
                matched = True
            cell = cell.before
        if not matched:
            print('Khong co ket qua.')

    @classmethod
    def _site_of(cls, url):
        scheme = url.find('://')
        slash = url.find('/')
        begin = scheme + 3 if scheme != -1 and (slash == -1 or slash > scheme) else 0
        stop = len(url)
        for mark in '/?#':
            at = url.find(mark, begin)
            if at != -1 and stop > at:
                stop = at
        host = url[begin:stop]
        port = host.find(':')
        host = host[:port] if -1 != port else host
        host = cls._lower(host)
        host = host[4:] if host.startswith('www.') else host
        result = host
        return result

    @staticmethod
    def _lower(text):
        result = text.lower()
        return result

    def _count_sites(self):
        tally = {}
        cell = self.first
        while cell is not None:
            host = self._site_of(cell.addr)
            tally[host] = tally.get(host, 0) + 1
            cell = cell.after
        result = tally
        return result

    def _drop_cell(self, cell):
        if cell is self.active:
            self.active = cell.before if cell.before is not None else cell.after
        if cell.before is not None:
            cell.before.after = cell.after
        else:
            self.first = cell.after
        if cell.after is not None:
            cell.after.before = cell.before
        else:
            self.last = cell.before
        cell.before = None
        cell.after = None

    def _unused_check(self, value):
        total = value * 3
        if False:
            return total + 1
        return total


def main():
    junk4 = 25
    junk4 = junk4 * 2 - 4
    browser = BrowserHistory()
    while True:
        print('\n1. Mo trang\n2. Back\n3. Forward\n4. Xem lich su\n5. Xoa toan bo\n6. Xoa theo website\n7. Thong ke\n8. Top 3 trang\n9. Tim kiem\n0. Thoat')
        option = input('Chon: ').strip()
        if option == '1':
            browser.visit(input('Nhap url: ').strip())
        elif option == '2':
            print('Lui lai:', browser.back())
        elif option == '3':
            print('Tien len:', browser.forward())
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
