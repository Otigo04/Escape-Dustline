"""A stand-in for the co-op match of the server, for tests with several copies of the game on one computer.

It speaks the same words as Nakama on /ws (match_join, match_data_send, op 100 to 102) and nothing else: no accounts, no
invitations. Whoever connects gets the next seat, the first one is the host. Only on 127.0.0.1.

  python tools/coop/relay.py [--port 7460] [--delay 75] [--jitter 20]

delay: milliseconds a message is held here, once per message, so a way there and back takes twice as long.
"""
import argparse, asyncio, base64, hashlib, json, random, time

SEATS, HOST_GONE, SEAT_HELD = 3, 15, 60


class Line:
    def __init__(self, reader, writer):
        self.reader, self.writer, self.next = reader, writer, 0.0

    async def read(self):
        text = b""
        while True:
            a, b = await self.reader.readexactly(2)
            size = b & 127
            if size == 126:
                size = int.from_bytes(await self.reader.readexactly(2), "big")
            elif size == 127:
                size = int.from_bytes(await self.reader.readexactly(8), "big")
            mask = await self.reader.readexactly(4) if b & 128 else b"\0\0\0\0"
            data = bytearray(await self.reader.readexactly(size))
            for i in range(size):
                data[i] ^= mask[i & 3]
            kind = a & 15
            if kind == 8:
                return None
            if kind == 9:
                self.frame(10, bytes(data))
                continue
            if kind == 10:
                continue
            text += data
            if a & 128:
                return text.decode()

    def frame(self, kind, data):
        n = len(data)
        head = bytes([128 | kind]) + (bytes([n]) if n < 126 else b"\x7e" + n.to_bytes(2, "big") if n < 65536 else b"\x7f" + n.to_bytes(8, "big"))
        if not self.writer.is_closing():
            self.writer.write(head + data)

    def say(self, what, wait=0.0):
        # held back, but never out of order
        now = asyncio.get_running_loop().time()
        self.next = max(self.next, now + wait)
        data = json.dumps(what).encode()
        asyncio.get_running_loop().call_at(self.next, self.frame, 1, data)


class Match:
    def __init__(self, args):
        self.args, self.seats, self.started, self.over = args, {}, False, False
        self.passed = self.dropped = self.bytes = 0

    def data(self, op, content):
        return {"match_data": {"match_id": "local", "op_code": str(op), "data": base64.b64encode(content).decode()}}

    def tell(self):
        players = [{"slot": s, "userId": p["user"], "name": p["name"], "code": "#TEST%02d" % s, "level": 5, "here": p["line"] is not None} for s, p in sorted(self.seats.items())]
        for s, p in self.seats.items():
            if p["line"]:
                p["line"].say(self.data(100, json.dumps({"map": "valeria", "started": self.started, "you": s, "players": players}).encode()))

    def end(self, reason):
        for p in self.seats.values():
            if p["line"]:
                p["line"].say(self.data(102, json.dumps({"reason": reason}).encode()))
        print("ended:", reason, flush=True)
        self.__init__(self.args)

    def join(self, line, user):
        for s, p in self.seats.items():
            if p["user"] == user:
                p["line"] = line
                return s
        if self.started:
            return "STARTED"
        free = [s for s in range(SEATS) if s not in self.seats]
        if not free:
            return "FULL"
        self.seats[free[0]] = {"user": user, "name": user, "line": line, "gone": 0, "window": 0, "sent": 0}
        return free[0]

    def left(self, line, on_purpose):
        for s, p in list(self.seats.items()):
            if p["line"] is not line:
                continue
            p["line"], p["gone"] = None, time.time()
            if on_purpose and s == 0:
                self.end("HOST_LEFT")
                return
            if on_purpose:
                del self.seats[s]
            self.tell()

    def take(self, line, op, content):
        slot = next((s for s, p in self.seats.items() if p["line"] is line), None)
        if slot is None:
            return
        p, second = self.seats[slot], int(time.time())
        if p["window"] != second:
            p["window"], p["sent"] = second, 0
        p["sent"] += 1
        if p["sent"] > 60 or len(content) > 8192:
            self.dropped += 1
            print("dropped a message of seat", slot, flush=True)
            return
        if op == 101:
            if slot == 0 and not self.started:
                self.started = True
                self.tell()
            return
        if not 1 <= op <= 99 or not content:
            return
        to, content = content[0], bytes([slot]) + content[1:]
        for s, other in self.seats.items():
            if s != slot and other["line"] and to in (255, s):
                other["line"].say(self.data(op, content), (self.args.delay + random.random() * self.args.jitter) / 1000)
                self.passed += 1
                self.bytes += len(content)

    async def watch(self):
        told = time.time()
        while True:
            await asyncio.sleep(1)
            for s, p in list(self.seats.items()):
                if p["line"] is None and time.time() - p["gone"] > (HOST_GONE if s == 0 else SEAT_HELD):
                    if s == 0:
                        self.end("HOST_LEFT")
                        break
                    del self.seats[s]
                    self.tell()
            if self.passed and time.time() - told >= 10:
                print("%.0f messages/s, %.1f KB/s, %d dropped, seats %s" % (self.passed / (time.time() - told), self.bytes / 1024 / (time.time() - told), self.dropped, sorted(self.seats)), flush=True)
                self.passed = self.bytes = 0
                told = time.time()


async def serve(match, reader, writer):
    head = (await reader.readuntil(b"\r\n\r\n")).decode()
    path = head.split(" ")[1]
    key = next(l.split(":", 1)[1].strip() for l in head.split("\r\n") if l.lower().startswith("sec-websocket-key"))
    accept = base64.b64encode(hashlib.sha1((key + "258EAFA5-E914-47DA-95CA-C5AB0DC85B11").encode()).digest()).decode()
    writer.write(("HTTP/1.1 101 Switching Protocols\r\nUpgrade: websocket\r\nConnection: Upgrade\r\nSec-WebSocket-Accept: " + accept + "\r\n\r\n").encode())
    user = path.split("token=")[-1] if "token=" in path else "nobody"
    line, purpose = Line(reader, writer), False
    try:
        while True:
            text = await line.read()
            if text is None:
                break
            m = json.loads(text)
            if "match_join" in m:
                slot = match.join(line, user)
                if isinstance(slot, str):
                    line.say({"cid": m.get("cid"), "error": {"code": 5, "message": slot}})
                    continue
                print("seat", slot, "is", user, flush=True)
                line.say({"cid": m.get("cid"), "match": {"match_id": "local"}})
                match.tell()
            elif "match_data_send" in m:
                d = m["match_data_send"]
                match.take(line, int(d["op_code"]), base64.b64decode(d.get("data", "")))
            elif "match_leave" in m:
                purpose = True
                break
            elif "ping" in m:
                line.say({"cid": m.get("cid"), "pong": {}})
    except (asyncio.IncompleteReadError, ConnectionError):
        pass
    match.left(line, purpose)
    writer.close()


async def main():
    p = argparse.ArgumentParser()
    p.add_argument("--port", type=int, default=7460)
    p.add_argument("--delay", type=float, default=30)
    p.add_argument("--jitter", type=float, default=15)
    args = p.parse_args()
    match = Match(args)
    server = await asyncio.start_server(lambda r, w: serve(match, r, w), "127.0.0.1", args.port)
    print("relay on 127.0.0.1:%d, %g ms" % (args.port, args.delay), flush=True)
    async with server:
        await asyncio.gather(server.serve_forever(), match.watch())


asyncio.run(main())
