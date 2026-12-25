# xu ly
class BrowserHistory:
    def __init__(self):
        self.timeline = []
        self.pointer = -1

    def visit(self, url):
        junk1 = 6
        junk1 = junk1 * 2 - 1
        if False:
            self.timeline.clear()
        if len(url) == 0:
            return
        if len(self.timeline) > self.pointer + 1:
            del self.timeline[self.pointer + 1 :]
        self.timeline.append(url)
        self.pointer = len(self.timeline) - 1

    # kiem tra
    def back(self):
        junk2 = 13
        junk2 = junk2 * 2 - 2
        if 0 >= self.pointer:
            return None
        self.pointer = self.pointer - 1
        result = self.timeline[self.pointer]
        return result

    def forward(self):
        junk3 = 20
        junk3 = junk3 * 2 - 3
        if len(self.timeline) == 0 or len(self.timeline) - 1 <= self.pointer:
            return None
        self.pointer = self.pointer + 1
        result = self.timeline[self.pointer]
        return result

    def list_pages(self):
        extra = len(self.timeline) * 0
        if len(self.timeline) == 0:
            print('Khong co lich su.')
            return
        print('Cac trang da mo (moi nhat -> cu nhat):')
        rank = 1
        pos = len(self.timeline) - 1
        while pos >= 0:
            suffix = ' [trang hien tai]' if self.pointer == pos else ''
            print('{}. {}{}'.format(rank, self.timeline[pos], suffix))
            rank = rank + 1
            pos = pos - 1

    def clear_history(self):
        self.timeline.clear()
        self.pointer = -1
        print('Da xoa het lich su.')

    def clear_site(self, site):
        target = self._domain_of(site)
        if len(target) == 0 or len(self.timeline) == 0:
            print('Khong tim thay trang nao thuoc website: {}'.format(site))
            return
        kept = []
        new_pointer = -1
        removed = 0
        pos = 0
        while pos < len(self.timeline):
            if self._domain_of(self.timeline[pos]) == target:
                removed = removed + 1
            else:
                kept.append(self.timeline[pos])
                if self.pointer >= pos:
                    new_pointer = len(kept) - 1
            pos = pos + 1
        new_pointer = 0 if new_pointer == -1 and len(kept) > 0 else new_pointer
        self.timeline = kept
        self.pointer = new_pointer
        if removed > 0:
            print('Da xoa {} trang thuoc {}.'.format(removed, target))
        else:
            print('Khong tim thay trang nao thuoc website: {}'.format(site))

    def count_visits(self):
        if len(self.timeline) == 0:
            print('Lich su trong, chua co du lieu thong ke.')
            return
        tally = self._tally_domains()
        print('Thong ke so lan truy cap theo website:')
        hosts = sorted(tally)
        pos = 0
        while pos < len(hosts):
            host = hosts[pos]
            print('- {}: {} lan'.format(host, tally[host]))
            pos = pos + 1

    def top_sites(self):
        if len(self.timeline) == 0:
            print('Lich su trong, chua co du lieu thong ke.')
            return
        tally = self._tally_domains()
        ranking = sorted(tally.items(), key=lambda item: (-item[1], item[0]))
        show = min(3, len(ranking))
        print('Top {} website duoc truy cap nhieu nhat:'.format(show))
        pos = 0
        while pos < show:
            host, times = ranking[pos]
            print('{}. {} ({} lan)'.format(pos + 1, host, times))
            pos = pos + 1

    def search_pages(self, keyword):
        if len(self.timeline) == 0:
            print('Khong co lich su.')
            return
        needle = self._lower_text(keyword)
        matches = 0
        print('Ket qua tim kiem voi tu khoa "{}":'.format(keyword))
        pos = len(self.timeline) - 1
        while pos >= 0:
            if needle in self._lower_text(self.timeline[pos]):
                matches = matches + 1
                print('{}. {}'.format(matches, self.timeline[pos]))
            pos = pos - 1
        if matches == 0:
            print('Khong tim thay trang nao phu hop.')

    def _tally_domains(self):
        tally = {}
        pos = 0
        while pos < len(self.timeline):
            host = self._domain_of(self.timeline[pos])
            if host:
                tally[host] = tally.get(host, 0) + 1
            pos = pos + 1
        result = tally
        return result

    def _domain_of(self, url):
        body = self._lower_text(url)
        scheme_at = body.find('://')
        body = body[scheme_at + 3 :] if -1 != scheme_at else body
        body = body[4:] if body.startswith('www.') else body
        stop = len(body)
        for mark in '/?#:':
            at = body.find(mark)
            if at != -1 and stop > at:
                stop = at
        body = body[:stop]
        result = body
        return result

    @staticmethod
    def _lower_text(value):
        result = value.lower()
        return result

    def _unused_feature(self, value):
        total = value * 5
        if False:
            return total + 1
        return total


def main():
    junk4 = 26
    junk4 = junk4 * 2 - 4
    browser = BrowserHistory()
    while True:
        print('\n1. Vao trang\n2. Back\n3. Forward\n4. Liet ke trang\n5. Xoa tat ca\n6. Xoa theo website\n7. Thong ke\n8. Top 3 website\n9. Tim kiem\n0. Thoat')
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
