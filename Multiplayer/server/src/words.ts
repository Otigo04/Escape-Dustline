// The word filter for names, clans and chat, in English, German and Turkish. It sees through the usual tricks: sch3isse, f u c k, fuuuck.
// "x" is the whole word, "x*" its beginning, "*x*" anywhere in it.

const BAD_WORDS = ("*fuck* *nigger* *nigga* *faggot* *asshole* *hitler* *hurensohn* *hurensoehn* *wichser* *fotze* *schlampe* *arschloch* *scheisse* *orospu* *siktir* *yarrak* *amcik* *aminakoy*"
    + " shit shits shitty bullshit bitch* cunt* whore* slut* retard* rape raped rapist* cock cocks pussy porn* penis dildo* blowjob* wank wanker* twat twats fag fags tranny trannies kike kikes spic spics chink chinks paki pakis kys"
    + " nazi* arsch scheiss* schiss fick* gefickt hure huren* nutte* spast spasti* missgeburt* kanake* neger* schwuchtel* mongo wixer* wixxer* vergas* judensau* zigeuner*"
    + " amk aq ibne* pezevenk* kahpe* gavat* sikerim sikeyim sikik yavsak* gotveren* pust pustlar").split(" ");
// These lose their meaning without the special letters: pic, got.
const BAD_EXACT = ["piç", "göt", "götün", "piçler"];
const BAD_PHRASES = ["kill yourself", "amina koy", "sieg heil", "heil hitler"];
const GOOD_WORDS = ["fickle", "fickleness", "retardant"];

const LETTERS: { [c: string]: string } = {
    "ä": "a", "à": "a", "á": "a", "â": "a", "ã": "a", "å": "a", "@": "a", "4": "a", "é": "e", "è": "e", "ê": "e", "ë": "e", "3": "e", "ı": "i", "í": "i", "ì": "i", "î": "i",
    "ï": "i", "1": "i", "!": "i", "ö": "o", "ó": "o", "ò": "o", "ô": "o", "õ": "o", "0": "o", "ü": "u", "ú": "u", "ù": "u", "û": "u", "ş": "s", "$": "s", "5": "s", "ß": "ss",
    "ç": "c", "ğ": "g", "7": "t", "ñ": "n", "ý": "y"
};

function plainLetters(text: string): string {
    // I with a dot becomes i and a separate dot
    return text.toLowerCase().replace(/\u0307/g, "").replace(/[^a-z\s]/g, function (c) { return LETTERS[c] || " "; });
}

function isBadWord(word: string): boolean {
    if (GOOD_WORDS.indexOf(word) >= 0)
        return false;
    return BAD_WORDS.some(function (bad) {
        const start = bad.charAt(0) === "*", end = bad.charAt(bad.length - 1) === "*";
        const stem = bad.replace(/\*/g, "");
        return start ? word.indexOf(stem) >= 0 : end ? word.indexOf(stem) === 0 : word === stem;
    });
}

// Whole names are also read without their spaces.
function hasBadWord(text: string, isName: boolean): boolean {
    if (text.toLowerCase().split(/[^a-zäöüßçğış]+/).some(function (w) { return BAD_EXACT.indexOf(w) >= 0; }))
        return true;
    const words = plainLetters(text).split(/\s+/).filter(function (w) { return w !== ""; });
    // letters that stand alone belong together
    const all: string[] = [];
    let single = "";
    words.concat("").forEach(function (w) {
        if (w.length === 1) {
            single += w;
            return;
        }
        if (single.length > 2)
            all.push(single);
        single = "";
        if (w !== "")
            all.push(w);
    });
    const line = " " + words.join(" ");
    if (BAD_PHRASES.some(function (p) { return line.indexOf(" " + p) >= 0; }))
        return true;
    if (isName)
        all.push(words.join(""));
    return all.some(function (w) {
        return isBadWord(w) || isBadWord(w.replace(/(.)\1{2,}/g, "$1")) || isBadWord(w.replace(/(.)\1{2,}/g, "$1$1")) || isBadWord(w.replace(/(.)\1+/g, "$1"));
    });
}

// Links, addresses and phone numbers: how strangers lure players out of the game.
function hasContact(text: string): boolean {
    return /https?:|www\.|\S@\S+\.|discord|t\.me|wa\.me/i.test(text)
        || /[a-z0-9-]{2,}\s?(\.|\(dot\)|\[dot\]|\sdot\s)\s?(com|net|org|de|gg|io|me|tv|ru|xyz|info|shop|app|link|site|online|co|tr|ly)(?![a-z])/i.test(text)
        || /\d{8,}/.test(text.replace(/(\d)[\s\-.\/()+]+(?=\d)/g, "$1"));
}
