// Talks to Nakama from server to server. The secret key stays in this process and never reaches a browser.
const url = process.env.NAKAMA_URL ?? "http://nakama:7350";
const key = process.env.HTTP_KEY ?? "";

export async function call(rpc: string, body: unknown): Promise<any> {
    const r = await fetch(`${url}/v2/rpc/${rpc}?http_key=${key}`, {
        method: "POST", headers: { "content-type": "application/json" }, body: JSON.stringify(JSON.stringify(body)), signal: AbortSignal.timeout(10000)
    });
    if (!r.ok)
        throw new Error(`${rpc}: HTTP ${r.status}`);
    return JSON.parse((await r.json()).payload);
}
