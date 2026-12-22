// Builds the artifact page (dustline-economy.html) from page.tpl.html and the data.
// With jsdom installed (npm i jsdom@24) it also renders the page once and prints the rule checks.
const fs = require("fs");
const path = require("path");
const dir = __dirname;
const strip = s => s.replace(/if \(typeof module[^\n]*\n?/, "");
const data = strip(fs.readFileSync(path.join(dir, "data.js"), "utf8")) + "\n" + fs.readFileSync(path.join(dir, "data2.js"), "utf8") + "\n" + fs.readFileSync(path.join(dir, "data3.js"), "utf8") + "\n" + strip(fs.readFileSync(path.join(dir, "checks.js"), "utf8"));
const html = fs.readFileSync(path.join(dir, "page.tpl.html"), "utf8").replace("/*DATA*/", () => data);
const out = process.argv[2] || path.join(dir, "dustline-economy.html");
fs.writeFileSync(out, html);
console.log("written", out, html.length, "bytes");
let JSDOM;
try { ({ JSDOM } = require("jsdom")); } catch (e) { console.log("jsdom missing, skipped the render check"); process.exit(0); }
const dom = new JSDOM("<!doctype html><html><head></head><body>" + html + "</body></html>", { runScripts: "dangerously", pretendToBeVisual: true });
dom.window.addEventListener("error", e => { console.log("ERROR", e.message); process.exitCode = 1; });
setTimeout(() => {
  const d = dom.window.document;
  console.log("items", d.querySelectorAll("#grid .card").length, "rules", [...d.querySelectorAll(".rule .pill")].map(p => p.textContent).join(" | "));
}, 300);
