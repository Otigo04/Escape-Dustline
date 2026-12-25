// Maintenance, oldest allowed version and feature switches. Changed in the admin portal, works at once and without a restart.

const SYSTEM = "00000000-0000-0000-0000-000000000000";

interface Service {
    maintenance: string;
    minVersion: string;
    // "on", "off" or "tester"
    features: { [name: string]: string };
}

function serviceOf(nk: nkruntime.Nakama): Service {
    const cached = nk.localcacheGet("service", "");
    if (cached)
        return JSON.parse(cached);
    const found = readOne(nk, "service", "main", SYSTEM);
    const service = (found ? found.value : { maintenance: "", minVersion: "0.0.0", features: {} }) as Service;
    nk.localcachePut("service", JSON.stringify(service), 30);
    return service;
}

function cleanService(data: any): Service | null {
    if (typeof data.maintenance !== "string" || data.maintenance.length > 200 || !isVersion(data.minVersion)
        || data.features === null || typeof data.features !== "object" || Array.isArray(data.features))
        return null;
    for (const name in data.features)
        if (!/^[a-z][a-z0-9_.]{1,39}$/.test(name) || ["on", "off", "tester"].indexOf(data.features[name]) < 0)
            return null;
    return { maintenance: data.maintenance.trim(), minVersion: data.minVersion, features: data.features };
}

function featuresFor(service: Service, tester: boolean): string[] {
    return Object.keys(service.features).filter(function (n) { return service.features[n] === "on" || (tester && service.features[n] === "tester"); }).sort();
}

// What the admins have marked on an account.
interface Flags {
    // unix seconds, 0: not banned
    bannedUntil: number;
    // what the player reads
    banText: string;
    tester: boolean;
    // may read the chat, but not write
    mutedUntil: number;
    muteText: string;
}

function flagsFrom(value: any): Flags {
    return { bannedUntil: (value && value.bannedUntil) || 0, banText: (value && value.banText) || "", tester: !!(value && value.tester),
        mutedUntil: (value && value.mutedUntil) || 0, muteText: (value && value.muteText) || "" };
}
