"""Run after dotnet build (Debug). Uses disposable ASP.NET Core test users and InMemory only."""
from datetime import date, timedelta
from html import unescape
from http.cookiejar import CookieJar
from pathlib import Path
import os
import re
import secrets
import socket
import subprocess
import tempfile
import time
from urllib.error import URLError, HTTPError
from urllib.parse import urlencode, urlsplit
from urllib.request import build_opener, HTTPCookieProcessor, ProxyHandler

WEB = Path(__file__).resolve().parents[1] / "src" / "SM.Web"


def request(client, path, form=None, expected=200):
    data = urlencode(form).encode() if form is not None else None
    try:
        response = client.open(base + path, data, timeout=10)
    except HTTPError as error:
        response = error
    with response:
        end = urlsplit(response.url).path
        print("GET" if data is None else "POST", path, "=>", response.status, end)
        assert response.status == expected, (path, response.status)
        return unescape(response.read().decode())


def post(client, path, page, **fields):
    token = re.search(r'name="__RequestVerificationToken"[^>]*value="([^"]+)"', page)
    assert token, "Missing antiforgery field"
    return request(client, path, dict(fields, __RequestVerificationToken=token[1]))


def login(number):
    client = build_opener(ProxyHandler({}), HTTPCookieProcessor(CookieJar()))
    page = request(client, "/Account/Login")
    post(client, "/Account/Login", page, UserName=f"user{number}@campus.local", Password=password)
    assert "还没有预约记录" in request(client, "/Reservations/My")
    return client


def slots(page):
    return {int(slot): int(left) for left, slot in re.findall(
        r'<a class="slot" data-left="(\d+)"[^>]*href="/Reservations/Create\?slotId=(\d+)', page)}


def run():
    a, b, c = map(login, (1, 2, 3))
    tomorrow = date.today() + timedelta(days=1)
    venues = request(a, f"/Venues?date={tomorrow}")
    assert "/Venues/Details/" in venues
    for venue in sorted(set(re.findall(r"/Venues/Details/(\d+)", venues))):
        details = f"/Venues/Details/{venue}?date={tomorrow}"
        available = slots(request(a, details))
        slot = next((s for s, left in available.items() if left >= 3), None)
        if slot:
            break
    else:
        raise AssertionError("Expected a seeded court with at least three seats")

    initial = available[slot]
    print("PASS M3 slot", slot, "initial seats", initial)

    def check_left(value):
        current = slots(request(a, details)).get(slot, 0)
        assert current == value, (current, value)
        print("PASS seats", current)

    create = "/Reservations/Create"
    form = request(a, f"{create}?slotId={slot}&size=3")
    second = "user2@campus.local"
    rejected = post(a, create, form, VenueSlotId=slot, ParticipantsInput=f"{second},{second}")
    assert "重复" in rejected
    check_left(initial)
    mine = post(a, create, rejected, VenueSlotId=slot, ParticipantsInput=second)
    oid = re.search(r'data-id="(\d+)" data-role="owner"', mine)[1]
    assert "待审核" in mine and "测试用户2" in mine
    check_left(initial - 2)
    detail = f"/Reservations/Details/{oid}"
    cancel = f"/Reservations/Cancel/{oid}"
    guest = request(b, "/Reservations/My")
    assert 'data-role="guest"' in guest and cancel not in guest
    request(c, detail, expected=403)
    denied = post(b, cancel, guest, id=oid)
    assert "仅预约发起人" in denied and "待审核" in denied
    print("PASS M4/M6 duplicate rejected, owner + guest, unrelated user 403, guest cancel denied")

    page = post(a, f"/Reservations/AddParticipant/{oid}", request(a, detail),
                userInput="user3@campus.local")
    assert "测试用户3" in page
    check_left(initial - 3)
    assert 'data-role="guest"' in request(c, "/Reservations/My")
    row = next(r for r in page.split("</tr>") if "测试用户3" in r)
    uid = re.search(r'name="participantUserId" value="([^"]+)"', row)[1]
    post(a, f"/Reservations/RemoveParticipant/{oid}", page, participantUserId=uid)
    check_left(initial - 2)
    assert "还没有预约记录" in request(c, "/Reservations/My")
    print("PASS R2 added and removed third user, membership refreshed")

    done = post(a, cancel, request(a, "/Reservations/My"), id=oid)
    assert "已取消" in done and cancel not in done
    check_left(initial)
    again = post(a, cancel, done, id=oid)
    assert "不能取消" in again
    check_left(initial)
    form = request(c, f"{create}?slotId={slot}&size=1")
    new = post(c, create, form, VenueSlotId=slot)
    assert "待审核" in new
    check_left(initial - 1)
    print("PASS R1/R3 cancel, repeat rejected, same slot booked again by a different user")


if __name__ == "__main__":
    if not __debug__:
        raise RuntimeError("Run without -O so HTTP assertions remain enabled.")
    with socket.socket() as sock:
        sock.bind(("127.0.0.1", 0))
        base = "http://127.0.0.1:" + str(sock.getsockname()[1])
    with tempfile.TemporaryDirectory() as temp:
        password = secrets.token_urlsafe(24) + "!aA1"
        env = dict(os.environ, HOME=temp, WEBSITE_INSTANCE_ID="local-smoke",
                   ASPNETCORE_URLS=base, ASPNETCORE_ENVIRONMENT="Development",
                   Database__UseInMemory="true", Seed__Enabled="true",
                   Seed__AdminPassword=secrets.token_urlsafe(24) + "!aA1",
                   Seed__UserPassword=password)
        with subprocess.Popen(["dotnet", "bin/Debug/net8.0/SM.Web.dll"], cwd=WEB,
                              env=env, stdout=subprocess.DEVNULL, stderr=subprocess.DEVNULL) as host:
            try:
                for attempt in range(80):
                    if host.poll() is not None:
                        raise RuntimeError("Web process exited during startup")
                    try:
                        with build_opener(ProxyHandler({})).open(base + "/Account/Login", timeout=3):
                            break
                    except URLError:
                        time.sleep(.25)
                else:
                    raise TimeoutError("Local website failed to start")
                run()
            finally:
                if host.poll() is None:
                    host.terminate()
