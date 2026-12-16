# xu ly
class BrowserHistory:
    def __init__(self):
        self.timeline = []
        self.pointer = -1

    def visit(self, url):
        if not url:
            return
        if self.pointer + 1 < len(self.timeline):
            del self.timeline[self.pointer + 1 :]
        self.timeline.append(url)
        self.pointer = len(self.timeline) - 1

    # kiem tra
    def back(self):
        if self.pointer <= 0:
            return None
        self.pointer -= 1
        return self.timeline[self.pointer]

    def forward(self):
        if not self.timeline or self.pointer >= len(self.timeline) - 1:
            return None
        self.pointer += 1
        return self.timeline[self.pointer]

    def list_pages(self):
        if not self.timeline:
            print('Lich su duyet web trong.')
            return
        print('Danh sach trang da mo (moi nhat -> cu nhat):')
        rank = 1
        for pos in range(len(self.timeline) - 1, -1, -1):
            suffix = ' [trang hien tai]' if pos == self.pointer else ''
            print(f'{rank}. {self.timeline[pos]}{suffix}')
            rank += 1

    def clear_history(self):
        self.timeline.clear()
        self.pointer = -1
        print('Da xoa toan bo lich su.')

    def clear_site(self, site):
        target = self._domain_of(site)
        if not target or not self.timeline:
            print(f'Khong tim thay trang nao thuoc website: {site}')
            return
        kept = []
        new_pointer = -1
        removed = 0
        for pos in range(len(self.timeline)):
            if self._domain_of(self.timeline[pos]) == target:
                removed += 1
            else:
                kept.append(self.timeline[pos])
                if pos <= self.pointer:
                    new_pointer = len(kept) - 1
        if new_pointer == -1 and kept:
            new_pointer = 0
        self.timeline = kept
        self.pointer = new_pointer
        if removed > 0:
            print(f'Da xoa {removed} trang thuoc {target}.')
        else:
            print(f'Khong tim thay trang nao thuoc website: {site}')

    def count_visits(self):
        if not self.timeline:
            print('Lich su trong, chua co du lieu thong ke.')
            return
        tally = self._tally_domains()
        print('Thong ke so lan truy cap theo website:')
        for host in sorted(tally):
            print(f'- {host}: {tally[host]} lan')

    def top_sites(self):
        if not self.timeline:
            print('Lich su trong, chua co du lieu thong ke.')
            return
        tally = self._tally_domains()
        ranking = sorted(tally.items(), key=lambda item: (-item[1], item[0]))
        show = min(3, len(ranking))
        print(f'Top {show} website duoc truy cap nhieu nhat:')
        for pos in range(show):
            host, times = ranking[pos]
            print(f'{pos + 1}. {host} ({times} lan)')

    def search_pages(self, keyword):
        if not self.timeline:
            print('Lich su duyet web trong.')
            return
        needle = self._lower_text(keyword)
        matches = 0
        print(f'Ket qua tim kiem voi tu khoa "{keyword}":')
        for pos in range(len(self.timeline) - 1, -1, -1):
            if needle in self._lower_text(self.timeline[pos]):
                matches += 1
                print(f'{matches}. {self.timeline[pos]}')
        if matches == 0:
            print('Khong tim thay trang nao phu hop.')

    @staticmethod
    def _lower_text(value):
        return value.lower()

    def _domain_of(self, url):
        body = self._lower_text(url)
        scheme_at = body.find('://')
        if scheme_at != -1:
            body = body[scheme_at + 3 :]
        if body.startswith('www.'):
            body = body[4:]
        stop = len(body)
        for mark in '/?#:':
            at = body.find(mark)
            if at != -1 and at < stop:
                stop = at
        return body[:stop]

    def _tally_domains(self):
        tally = {}
        for link in self.timeline:
            host = self._domain_of(link)
            if host:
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
