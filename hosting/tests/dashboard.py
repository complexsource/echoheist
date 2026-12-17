"""Local test only. Creates a disposable guest and removes it after the test."""
from pathlib import Path
import json,os
from playwright.sync_api import sync_playwright,expect
ROOT=Path(__file__).resolve().parents[2]
out=ROOT/'Builds/Hosting17'
url='http://127.0.0.1:18770'
secret=(Path(os.environ['LOCALAPPDATA'])/'EchoHeist/local-dashboard-key.txt').read_text().strip()
with sync_playwright() as p:
    api=p.request.new_context(base_url=url)
    assert api.get('/admin/data/overview').status==401
    assert api.post('/admin/data/login',data={'key':secret}).status==403
    assert api.post('/admin/data/login',data={'key':'bad'},headers={'Origin':url,'X-Echo-Admin':'1'}).status==401
    assert api.get('/api/me',headers={'Origin':'https://example.org'}).status==403
    for private in ['/.env','/schema.sql','/server.mjs','/runtime/wwwroot/main.mjs','/package.json','/signin/Apple','/signin/Google']:
        assert api.get(private).status==404,private
    guest=api.post('/api/guest',data={}).json()
    pid=guest['id']
    auth={'X-Echo-Rules':'10','Authorization':'Bearer '+guest['token']}
    try:
        policy=api.get('/api/privacy',headers=auth).json()
        assert api.put('/api/privacy',data={**policy,'rankings':True},headers=auth).ok
        assert api.put('/api/profile',data={'name':'QA-River','avatar':3},headers=auth).ok
        tape=(ROOT/'Builds/Link16/1.tape').read_text()
        assert api.post('/api/race',data={'level':1,'mode':1,'kind':'campaign','tape':tape},headers=auth).ok
        def visible():
            return len(api.get('/api/board?kind=campaign&level=1&mode=1&friend='+pid,headers=auth).json())==1
        assert visible()
        for engine,w,h in [('chrome',1440,950),('webkit',390,844)]:
            browser=p.chromium.launch(channel='chrome') if engine=='chrome' else p.webkit.launch()
            page=browser.new_page(base_url=url,viewport={'width':w,'height':h})
            errors=[]
            page.on('pageerror',lambda err:errors.append(str(err)))
            page.goto(url+'/admin/')
            page.locator('input[name=secret]').fill(secret)
            page.get_by_text('Open dashboard').click()
            expect(page.get_by_text('Verified records')).to_be_visible()
            page.evaluate('document.fonts.ready')
            assert page.evaluate('document.documentElement.scrollWidth<=innerWidth')
            page.screenshot(path=out/('dashboard-'+engine+'.png'),full_page=True)
            data=page.request.get(url+'/admin/data/players')
            assert data.ok and not any(t in data.text() for t in ['"save"','token','hash','recovery','invite','tape'])
            assert page.request.post(url+'/admin/data/visibility',data={'id':pid,'hidden':True,'reason':'test'}).status==403
            if w<=800:page.get_by_label('Dashboard section').select_option('board')
            else:page.get_by_role('button',name='Rankings').click()
            expect(page.get_by_text('QA-River')).to_be_visible()
            page.get_by_label('Competition').select_option('weekly')
            expect(page.locator('table')).to_be_visible()
            page.get_by_label('Competition').select_option('daily')
            expect(page.locator('table')).to_be_visible()
            if w<=800:page.get_by_label('Dashboard section').select_option('players')
            else:page.get_by_role('button',name='Players',exact=True).click()
            page.get_by_label('Search players').fill(pid)
            expect(page.locator('tbody tr')).to_have_count(1)
            assert page.evaluate('document.documentElement.scrollWidth<=innerWidth')
            for action,label in [('Hide','Hide from rankings'),('Restore','Restore rankings')]:
                page.get_by_role('button',name=action,exact=True).click()
                page.locator('input[name=reason]').fill('Automated visibility check')
                page.get_by_role('button',name=label,exact=True).click()
                expect(page.locator('dialog')).to_have_count(0)
                assert visible()==(action=='Restore')
                assert api.get('/api/me',headers=auth).ok
            if w<=800:page.get_by_label('Dashboard section').select_option('audit')
            else:page.get_by_role('button',name='Activity log').click()
            expect(page.get_by_text('Automated visibility check').first).to_be_visible()
            page.get_by_text('Sign out').click()
            expect(page.locator('input[name=secret]')).to_be_visible()
            assert page.request.get('/admin/data/overview').status==401
            assert not errors,errors
            browser.close()
            print('PASS',engine,'access, dashboard, search, rankings, moderation, activity log, logout')
    finally:
        api.delete('/api/account',headers=auth)
