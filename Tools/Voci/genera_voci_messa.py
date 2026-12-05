#!/usr/bin/env python3
"""
Genera le voci di Family Time (i capitoli della messa), in italiano e in inglese.

Legge le battute dai file dei dialoghi (Assets/_Project/Messa/Resources/Dialoghi per l'italiano, Dialoghi_en per
l'inglese) e crea un .ogg per battuta in Assets/_Project/Messa/Resources/Voci (italiano) e Voci_en (inglese), col nome
<personaggio>_<md5 del testo>: è il nome che cerca il gioco. Se una battuta cambia, la sua voce non c'è più e il gioco
usa il borbottio finché non si rilancia lo script.

Usa le stesse cose dello script delle voci di Guys Night (genera_voci.py: modelli, pulizia, ffmpeg):
    pip install torch "coqui-tts[codec]" six        (e ffmpeg, espeak-ng)
    python Tools/Voci/genera_voci_messa.py --models <cartella con it_male/, it_female/, en_vctk/>
    python Tools/Voci/genera_voci_messa.py --models ... --lang en
Genera solo le voci che mancano (--force per rifarle tutte) e cancella quelle delle battute che non ci sono più.
La voce di ogni personaggio (tono, velocità, effetti) è nelle tabelle IT e EN qui sotto.
"""
import argparse, glob, hashlib, os, re, sys, tempfile, unicodedata

HERE = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, HERE)
import genera_voci as gv   # for_tts, cleaner, clean_chain, encode, GLOBAL_SPEED, HUMAN_SPEED

ROOT = gv.ROOT
MESSA = os.path.join(ROOT, "Assets/_Project/Messa/Resources")

CHURCH = "aecho=0.8:0.75:70|140:0.22|0.12"          # la chiesa grande: un filo di eco
MASK = gv.VOICES["militare"][3]                      # la maschera antigas / la radio dei militari

# personaggio: (modello, tono, velocità, effetti)
IT = {
    "figliolo": ("female", 1.20, 1.00, ""),
    "marilu":   ("female", 1.00, 0.97, ""),
    "peggy":    ("female", 1.06, 1.02, ""),
    "doris":    ("female", 0.90, 0.94, ""),
    "cassiera": ("female", 1.08, 1.06, ""),
    "fedela":   ("female", 1.02, 1.00, ""),
    "giustino": ("male",   0.92, 0.97, ""),
    "jeff":     ("male",   1.00, 1.00, ""),
    "earl":     ("male",   0.86, 0.93, ""),
    "pastore":  ("male",   0.90, 0.90, CHURCH),
    "hank":     ("male",   0.88, 1.00, ""),
    "walt":     ("male",   1.06, 1.04, ""),
    "commesso": ("male",   1.10, 1.08, ""),
    "cliente":  ("male",   0.95, 0.98, ""),
    "fedele":   ("male",   0.97, 1.00, ""),
    "militare": ("male",   0.84, 0.95, MASK),
    "radio":    gv.VOICES["radio"],
}
# personaggio: (voce VCTK, tono, velocità, effetti)
EN = {
    "figliolo": ("p339", 1.12, 1.02, ""),
    "marilu":   ("p306", 0.98, 0.96, ""),
    "peggy":    ("p294", 1.04, 1.02, ""),
    "doris":    ("p297", 0.92, 0.95, ""),
    "cassiera": ("p341", 1.06, 1.06, ""),
    "fedela":   ("p345", 1.00, 1.00, ""),
    "giustino": ("p317", 0.97, 0.96, ""),
    "jeff":     ("p330", 1.00, 1.00, ""),
    "earl":     ("p254", 0.92, 0.94, ""),
    "pastore":  ("p299", 0.95, 0.92, CHURCH),
    "hank":     ("p287", 0.95, 1.00, ""),
    "walt":     ("p301", 1.04, 1.05, ""),
    "commesso": ("p334", 1.06, 1.08, ""),
    "cliente":  ("p272", 1.00, 0.98, ""),
    "fedele":   ("p258", 1.00, 1.00, ""),
    "militare": gv.EN_VOICES["militare"],
    "radio":    gv.EN_VOICES["radio"],
}

VOLUME = 1.2                                          # +20% (le voci si sentivano poco)

ALIASES = {"mamma": "marilu", "madre": "marilu", "papa": "giustino", "padre": "giustino",
           "protagonista": "figliolo", "giocatore": "figliolo", "bambino": "figliolo"}

def plain(s):
    s = unicodedata.normalize("NFD", s.strip().lower())
    s = "".join(c for c in s if unicodedata.category(c) != "Mn")
    for art in ("il ", "la ", "lo ", "l'"):
        if s.startswith(art): s = s[len(art):].strip()
    return s

def speaker_id(name):
    n = plain(name)
    return ALIASES.get(n, n.replace(" ", "_"))

def lines_of(folder):
    """(personaggio, testo) di tutte le battute dei file (non le scritte a schermo, non risate e applausi)."""
    out = set()
    for path in glob.glob(os.path.join(folder, "*.txt")):
        kind, inside = "", False
        for raw in open(path, encoding="utf-8").read().replace("\r", "").split("\n"):
            s = raw.strip()
            if not s or s.startswith(("#", "===", "---")): continue
            up = s.upper()
            if up.startswith("CHIAVE:"): kind, inside = "", False; continue
            if up.startswith("TIPO:"): kind = plain(s[5:]); continue
            if up.startswith(("SONO:", "CONTESTO:")): continue
            if up.startswith(("DIALOGO:", "TESTI:")): inside = True; continue
            if not inside or kind.startswith("testi"): continue
            if s.startswith("(") and s.endswith(")"): continue
            c = s.find(":")
            if c <= 0: continue
            who, said = s[:c], s[c + 1:].strip()
            for arrow in ("→", "->", ">"):
                if arrow in who: who = who[:who.index(arrow)]; break
            if said and re.search(r"[A-Za-zÀ-ÿ]", said): out.add((speaker_id(who), said))
    return sorted(out)

def calm_caps(t):
    """LE PAROLE URLATE in maiuscolo: il sintetizzatore le leggerebbe lettera per lettera. Si leggono normali."""
    return re.sub(r"\b([A-ZÀ-Ù][A-ZÀ-Ù']+)\b", lambda m: m.group(1).lower(), t)

def key(speaker, text):
    return f"{speaker}_{hashlib.md5(text.encode('utf-8')).hexdigest()[:10]}"

def run(args, lang):
    from TTS.api import TTS
    folder = os.path.join(MESSA, "Dialoghi" if lang == "it" else "Dialoghi_en")
    out = os.path.join(MESSA, "Voci" if lang == "it" else "Voci_en")
    os.makedirs(out, exist_ok=True)
    table = gv.english_table() if lang == "en" else {}
    engines = {}
    def engine(name):
        if name not in engines:
            if lang == "it":
                d = os.path.join(args.models, f"it_{name}", f"tts_models--it--mai_{name}--vits")
            else:
                d = os.path.dirname(glob.glob(os.path.join(args.models, "en_vctk", "**", "model_file.pth"), recursive=True)[0])
            engines[name] = TTS(model_path=os.path.join(d, "model_file.pth"), config_path=os.path.join(d, "config.json"), progress_bar=False)
            gv.cleaner(engines[name])
        return engines[name]
    wanted, made = set(), 0
    for speaker, text in lines_of(folder):
        # il gioco passa ogni battuta dalla tabella delle traduzioni di Guys Night: la chiave è sul testo che mostra
        shown = table.get(text, text)
        k = key(speaker, shown)
        wanted.add(k + ".ogg")
        dst = os.path.join(out, k + ".ogg")
        if os.path.exists(dst) and not args.force: continue
        voices = IT if lang == "it" else EN
        if speaker not in voices: print("  (personaggio senza voce:", speaker, ")"); continue
        a, pitch, speed, extra = voices[speaker]
        with tempfile.TemporaryDirectory() as tmp:
            wav = os.path.join(tmp, "v.wav")
            if lang == "it":
                spoken = gv.for_tts(calm_caps(shown))
                if not spoken: continue
                engine(a).tts_to_file(text=spoken, file_path=wav)
                tempo = speed * gv.GLOBAL_SPEED * gv.HUMAN_SPEED
            else:
                spoken = re.sub(r"\.{3,}", ", ", calm_caps(shown).replace('"', "")).strip(" ,")
                if not re.search(r"[A-Za-z]", spoken): continue
                engine("vctk").tts_to_file(text=spoken, speaker=a, file_path=wav)
                tempo = speed
            filters = gv.clean_chain(pitch, tempo)
            if extra: filters.append(extra)
            filters += [f"volume={VOLUME}", "alimiter=limit=0.97:level=false"]   # un po' più forti delle voci di Guys Night
            gv.encode(wav, filters, dst, pitch, tempo, extra)
        made += 1
        print(f"[{lang} {made}] {speaker}: {shown}")
    for f in os.listdir(out):
        if f.endswith(".ogg") and f not in wanted:
            os.remove(os.path.join(out, f))
            if os.path.exists(os.path.join(out, f + ".meta")): os.remove(os.path.join(out, f + ".meta"))
            print("rimossa", f)
    print(f"Fatto ({lang}): {made} voci nuove, {len(wanted)} battute in tutto.")

def main():
    ap = argparse.ArgumentParser()
    ap.add_argument("--models", required=True)
    ap.add_argument("--lang", default="both", help="it, en o both")
    ap.add_argument("--force", action="store_true")
    args = ap.parse_args()
    for lang in (["it", "en"] if args.lang == "both" else [args.lang]):
        run(args, lang)

if __name__ == "__main__":
    main()
