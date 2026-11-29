#!/usr/bin/env python3
"""
Prepara i suoni registrati (Assets/_Project/Horror/Audio/*.mp3) per il gioco, in Assets/_Project/Horror/Audio/Gioco/*.ogg:
 - colpi singoli (porte, bussate, pugni, scricchiolii): via i silenzi all'inizio e alla fine, mono (sono suoni nel mondo),
   volume portato al massimo pulito (-1 dB di picco)
 - loop (notte, incendio, sirene, ronzio, cane, respiro): bordi ripuliti, volume uniforme, e la fine che sfuma
   dentro l'inizio (1 s) così il giro non si sente
I file originali restano come sono. Uso: python3 Tools/Audio/prepara_suoni.py
"""
import os, re, subprocess

ROOT = os.path.dirname(os.path.dirname(os.path.dirname(os.path.abspath(__file__))))
SRC = os.path.join(ROOT, "Assets/_Project/Horror/Audio")
OUT = os.path.join(SRC, "Gioco")

# nome finale: (file sorgente, tipo, mono)
SOUNDS = {
    "porta_cigola":        ("apertura che cigola.mp3", "shot", True),
    "bussare":             ("bussare normale.mp3", "shot", True),
    "bussare_forte":       ("bussare forte.mp3", "shot", True),
    "pugni_porta":         ("pugni su una porta incastrata.mp3", "shot", True),
    "legno_scricchiola_1": ("legno che scricchiola (1).mp3", "shot", True),
    "legno_scricchiola_2": ("legno che scricchiola (2).mp3", "shot", True),
    "creatura_cantina":    ("Rumore Creatura quando si è in cantina.mp3", "shot", False),
    "elicottero":          ("Elicottero.mp3", "shot", False),
    "battito":             ("Battito del cuore (Loop).mp3", "raw", False),
    "notte":               ("Notte in periferia.mp3", "loop", True),
    "incendio":            ("Incendio della centrale.mp3", "loop", True),
    "sirene":              ("Sirene(ambulanza).mp3", "loop", False),
    "ronzio":              ("ronzio.mp3", "loop", True),
    "cane":                ("cane che abbaia.mp3", "loop", True),
    "respiro":             ("Respiro di Muark.mp3", "loop", True),
}

def run(args):
    return subprocess.run(args, capture_output=True, text=True)

def peak(path, af=""):
    r = run(["ffmpeg", "-hide_banner", "-nostats", "-i", path] + (["-af", af + ",volumedetect"] if af else ["-af", "volumedetect"]) + ["-f", "null", "-"])
    m = re.search(r"max_volume: (-?[\d.]+) dB", r.stderr)
    return float(m.group(1)) if m else 0.0

def duration(path):
    r = run(["ffprobe", "-v", "error", "-show_entries", "format=duration", "-of", "csv=p=0", path])
    return float(r.stdout.strip())

TRIM = ("silenceremove=start_periods=1:start_threshold=-50dB:start_silence=0.02,"
        "areverse,silenceremove=start_periods=1:start_threshold=-50dB:start_silence=0.05,areverse")

def main():
    os.makedirs(OUT, exist_ok=True)
    tmp = os.path.join(OUT, "_tmp.wav")
    for name, (src, kind, mono) in SOUNDS.items():
        path = os.path.join(SRC, src)
        if not os.path.exists(path):
            print("manca", src); continue
        dst = os.path.join(OUT, name + ".ogg")
        ch = ["-ac", "1"] if mono else ["-ac", "2"]
        if kind == "raw":
            gain = -2.0 - peak(path)
            run(["ffmpeg", "-y", "-loglevel", "error", "-i", path, "-af", f"volume={gain:.2f}dB,aresample=44100"] + ch + ["-c:a", "libvorbis", "-q:a", "6", dst])
        elif kind == "shot":
            af = TRIM + (",afade=t=in:d=0.01,areverse,afade=t=in:d=0.08,areverse" if name != "elicottero" else ",afade=t=in:d=2,areverse,afade=t=in:d=3,areverse")
            gain = -2.0 - peak(path, af)
            run(["ffmpeg", "-y", "-loglevel", "error", "-i", path, "-af", f"{af},volume={gain:.2f}dB,aresample=44100"] + ch + ["-c:a", "libvorbis", "-q:a", "6", dst])
        else:
            # loop: bordi ripuliti e volume uniforme in un file di lavoro, poi la dissolvenza incrociata
            run(["ffmpeg", "-y", "-loglevel", "error", "-i", path, "-af", TRIM + ",loudnorm=I=-20:TP=-2,aresample=44100"] + ch + [tmp])
            d, c = duration(tmp), 1.0
            body, tail = os.path.join(OUT, "_body.wav"), os.path.join(OUT, "_tail.wav")
            run(["ffmpeg", "-y", "-loglevel", "error", "-i", tmp, "-af", f"atrim=start=0:end={d - c:.3f},asetpts=PTS-STARTPTS,afade=t=in:d={c}:curve=tri", body])
            run(["ffmpeg", "-y", "-loglevel", "error", "-i", tmp, "-af", f"atrim=start={d - c:.3f},asetpts=PTS-STARTPTS,afade=t=out:d={c}:curve=tri", tail])
            r = run(["ffmpeg", "-y", "-loglevel", "error", "-i", body, "-i", tail, "-filter_complex",
                     "[0:a][1:a]amix=inputs=2:duration=first:normalize=0[o]", "-map", "[o]"] + ch + ["-c:a", "libvorbis", "-q:a", "6", dst])
            for f in (body, tail): os.remove(f)
            if r.returncode != 0: print(r.stderr)
        print(f"{name:22s} {duration(dst):6.2f} s  picco {peak(dst):5.1f} dB")
    if os.path.exists(tmp): os.remove(tmp)

if __name__ == "__main__":
    main()
