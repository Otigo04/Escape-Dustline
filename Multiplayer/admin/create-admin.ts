// Creates an admin or gives one a new password: node create-admin.ts <name> [owner|support|moderation|read|off]
import { randomBytes } from "node:crypto";
import { hash, newSecret, stepOf } from "./auth.ts";
import { call } from "./nakama.ts";

const [name, role = "owner"] = process.argv.slice(2);
if (!/^[a-z0-9_-]{2,20}$/.test(name ?? "")) {
    console.error("Name: 2 bis 20 Zeichen aus a-z, 0-9, _ und -");
    process.exit(1);
}
if (role === "off") {
    const old = await call("admin_user_get", { name });
    console.log(old.ok && (await call("admin_user_set", { name, ...old.data, disabled: true })).ok ? "Zugang entzogen." : "Diesen Zugang gibt es nicht.");
    process.exit(0);
}

// Reads a line without showing it.
function ask(question: string, hidden: boolean): Promise<string> {
    process.stdout.write(question);
    return new Promise((done) => {
        let text = "";
        const input = process.stdin;
        input.setRawMode?.(true);
        input.setEncoding("utf8");
        input.resume();
        const on = (chunk: string) => {
            for (const c of chunk) {
                if (c === "\u0003") process.exit(1);
                if (c === "\r" || c === "\n") {
                    input.off("data", on);
                    input.setRawMode?.(false);
                    input.pause();
                    process.stdout.write("\n");
                    return done(text);
                }
                if (c === "\u007f" || c === "\b") {
                    if (text && !hidden) process.stdout.write("\b \b");
                    text = text.slice(0, -1);
                } else {
                    text += c;
                    if (!hidden) process.stdout.write(c);
                }
            }
        };
        input.on("data", on);
    });
}

let password = "";
for (;;) {
    password = await ask("Neues Passwort (mindestens 12 Zeichen, unsichtbar): ", true);
    if (password.length < 12) console.log("Zu kurz.");
    else if (password === await ask("Noch einmal: ", true)) break;
    else console.log("Stimmt nicht überein.");
}
const totp = newSecret();
console.log(`\nIn der Code-App (z. B. Google Authenticator) "Schlüssel eingeben" wählen:\n\n  Konto:      Dustline (nur zur Anzeige in der App)\n  Schlüssel:  ${totp.match(/.{4}/g)!.join(" ")}\n  Typ:        zeitbasiert\n`);
while (!stepOf(totp, (await ask("Code aus der App: ", false)).replace(/\s/g, "")))
    console.log("Passt nicht, nächsten Code versuchen.");

const salt = randomBytes(16).toString("hex");
const answer = await call("admin_user_set", { name, role, salt, hash: hash(password, salt), totp });
console.log(answer.ok ? `Fertig, du kannst dich anmelden. Name im Portal: ${name}` : "Fehler: " + answer.code);
