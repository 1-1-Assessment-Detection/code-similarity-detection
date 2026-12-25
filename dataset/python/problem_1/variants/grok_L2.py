# xu ly
class BrowserHistory:
    def __init__(self):
        self.trail = []
        self.position = -1
        self.hit_count = {}

    def visit(self, url):
        if len(self.trail) > self.position + 1:
            del self.trail[self.position + 1 :]
        self.trail.append(url)
        self.position = len(self.trail) - 1
        host = self._domain_for(url)
        self.hit_count[host] = self.hit_count.get(host, 0) + 1

    # kiem tra
    def back(self):
        if 0 >= self.position:
            return None
        self.position = self.position - 1
        return self.trail[self.position]

    def forward(self):
        if 0 > self.position or len(self.trail) <= self.position + 1:
            return None
        self.position = self.position + 1
        return self.trail[self.position]

    def list_pages(self):
        if len(self.trail) == 0:
            print('Lich su trong')
            return
        for pos in range(len(self.trail) - 1, -1, -1):
            text = self.trail[pos]
            if self.position == pos:
                text += '  <-- hien tai'
            print(text)

    def clear_history(self):
        self.trail.clear()
        self.position = -1
        self.hit_count.clear()

    def clear_site(self, site):
        if len(self.trail) == 0:
            return
        active_url = self.trail[self.position] if 0 <= self.position else ''
        kept = []
        for link in self.trail:
            if self._domain_for(link) != site:
                kept.append(link)
            else:
                self.hit_count[site] = self.hit_count.get(site, 0) - 1
                if 0 >= self.hit_count[site]:
                    self.hit_count.pop(site, None)
        self.trail = kept
        self.position = -1
        if active_url:
            for pos, link in enumerate(self.trail):
                if link == active_url:
                    self.position = pos
                    break
        if 0 > self.position and len(self.trail) != 0:
            self.position = len(self.trail) - 1

    def count_visits(self):
        if len(self.hit_count) == 0:
            print('Chua co du lieu thong ke.')
            return
        for host in sorted(self.hit_count):
            print('{}: {} lan'.format(host, self.hit_count[host]))

    def top_sites(self):
        if len(self.hit_count) == 0:
            print('Chua co du lieu thong ke.')
            return
        ranking = list(self.hit_count.items())
        ranking.sort(key=lambda pair: (-pair[1], pair[0]))
        for order, (host, times) in enumerate(ranking[:3], start=1):
            print('{}. {} ({} lan)'.format(order, host, times))

    def search_pages(self, keyword):
        matched = False
        for link in self.trail:
            if keyword in link:
                print(link)
                matched = True
        if not matched:
            print('Khong tim thay ket qua.')

    def _domain_for(self, url):
        body = url
        at = body.find('://')
        if -1 != at:
            body = body[at + 3 :]
        at = body.find('/')
        if -1 != at:
            body = body[:at]
        if body.startswith('www.'):
            body = body[4:]
        return body


def main():
    browser = BrowserHistory()
    while True:
        print('\n1. Mo trang\n2. Back\n3. Forward\n4. Danh sach\n5. Xoa het\n6. Xoa theo website\n7. Thong ke\n8. Top 3 trang\n9. Tim kiem\n0. Thoat')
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
