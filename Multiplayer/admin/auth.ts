import { createHmac, randomBytes, scryptSync, timingSafeEqual } from "node:crypto";

const BASE32 = "ABCDEFGHIJKLMNOPQRSTUVWXYZ234567";

export function newSecret(): string {
    return [...randomBytes(32)].map((b) => BASE32[b % 32]).join("");
}

export function hash(password: string, salt: string): string {
    return scryptSync(password.normalize("NFKC"), Buffer.from(salt, "hex"), 32, { N: 1 << 15, r: 8, p: 1, maxmem: 64 * 1024 * 1024 }).toString("hex");
}

export function same(a: string, b: string): boolean {
    const x = Buffer.from(a), y = Buffer.from(b);
    return x.length === y.length && timingSafeEqual(x, y);
}

// RFC 6238 as every authenticator app does it: SHA-1, 6 digits, 30 seconds.
export function codeAt(secret: string, step: number): string {
    let bits = "";
    for (const c of secret)
        bits += BASE32.indexOf(c).toString(2).padStart(5, "0");
    const key = Buffer.from(bits.match(/.{8}/g)!.map((b) => parseInt(b, 2)));
    const counter = Buffer.alloc(8);
    counter.writeBigUInt64BE(BigInt(step));
    const mac = createHmac("sha1", key).update(counter).digest();
    const at = mac[19] & 15;
    return String((mac.readUInt32BE(at) & 0x7fffffff) % 1000000).padStart(6, "0");
}

// The step a code belongs to, or 0. One step of tolerance for clocks that are off.
export function stepOf(secret: string, code: string, now = Date.now()): number {
    const step = Math.floor(now / 30000);
    for (const s of [step, step - 1, step + 1])
        if (same(codeAt(secret, s), code))
            return s;
    return 0;
}
