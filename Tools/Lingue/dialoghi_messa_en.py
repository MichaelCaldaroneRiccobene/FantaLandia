#!/usr/bin/env python3
"""
Crea la versione inglese dei dialoghi di Family Time (Assets/_Project/Messa/Resources/Dialoghi_en) partendo da quelli
italiani (Resources/Dialoghi): stessa struttura, stesse CHIAVI, stessi nomi dei personaggi e stessi tasti tra [ ];
cambia solo il testo delle battute e delle scritte (tabella TR qui sotto: italiano -> inglese).

Uso:  python Tools/Lingue/dialoghi_messa_en.py
Se nei file italiani c'è una battuta nuova o cambiata che non è nella tabella, lo script la elenca: si aggiunge la
traduzione qui sotto (o si scrive direttamente nel file inglese) e si rilancia.
ATTENZIONE: rilanciarlo riscrive i file inglesi (le modifiche fatte a mano nei file inglesi si perdono: meglio
mettere le traduzioni qui).
"""
import os, re, sys
ROOT = os.path.dirname(os.path.dirname(os.path.dirname(os.path.abspath(__file__))))
SRC = os.path.join(ROOT, "Assets/_Project/Messa/Resources/Dialoghi")
DST = os.path.join(ROOT, "Assets/_Project/Messa/Resources/Dialoghi_en")
NAMES = {
    "Capitolo 1 - La Chiesa.txt": "Chapter 1 - The Church.txt",
    "Capitolo 2 - Casa.txt": "Chapter 2 - Home.txt",
    "Capitolo 3 - La stazione di servizio.txt": "Chapter 3 - The Gas Station.txt",
    "Capitolo 4 - La strada.txt": "Chapter 4 - The Road.txt",
}

TR = {
# ---------------------------------------------------------------- capitolo 1
"Figlio... Seguimi.": "Son... Follow me.",
"Figlio, Muoviti!.": "Son, hurry up!",
"Dicono che oggi pomeriggio piove.": "They say it's gonna rain this afternoon.",
"Speriamo. Il mais ne ha bisogno.": "Let's hope. The corn needs it.",
"Avete visto il nuovo negozio sulla statale?": "You seen the new store out on the highway?",
"Non conviene andarci, troppo costoso.": "Not worth it. Way too pricey.",
"Non sento più quelli di Chicago, chissà cosa gli sarà successo.": "Haven't heard from the folks in Chicago. Wonder what happened to them.",
"Sarà il telefono. Qui funziona quando gli pare.": "It's the phone. Out here it works when it feels like it.",
"Mio nipote ha fatto il primo fuoricampo venerdi.": "My grandson hit his first home run on Friday.",
"Bravo ragazzo.": "Good kid.",
"Buongiorno, Marilù!": "Morning, Marilù!",
"Ciao, giovanotto.": "Hey there, young man.",
"Buongiorno a voi!": "Good morning to you!",
"Figlio, vieni. Siediti qui.": "Son, come here. Sit down.",
"Siediti, figlio!.": "Sit down, son!",
"Amici. Buongiorno.": "Friends. Good morning.",
"Vedo che anche oggi abbiamo fatto fatica ad alzarsi giusto?": "I see we had a hard time getting out of bed again today, right?",
"Traquilli oggi saro breve.": "Relax, I'll keep it short today.",
"Abbiamo ragione da credere, che il tempo sia arrivato.": "We have reason to believe that the time has come.",
"State in guardia.": "Stay on your guard.",
"Amen.": "Amen.",
"E quando verrà il giorno, nessuno di noi resterà indietro.": "And when the day comes, none of us will be left behind.",
"Andate in pace. E tenete pronti i vostri cari.": "Go in peace. And keep your loved ones ready.",
"Vai a farti un giro, torno subito.": "Go take a walk around, I'll be right back.",
"Marilù! Come stai?": "Marilù! How are you?",
"Sempre in tensione, si tira avanti.": "On edge, as always. Getting by.",
"Giustino è sempre scontroso?": "Is Giustino still grumpy?",
"Secondo me dovresti lasciarlo al suo... destino.": "If you ask me, you should leave him to his... fate.",
"Non posso... un giorno cambierà idea.": "I can't... one day he'll change his mind.",
"Speriamo.": "Let's hope so.",
"Allora ci vediamo.": "See you around, then.",
"Andiamo, a casa.": "Let's go. Home.",
"Dai muoviti!": "Come on, move it!",
"Figlio! Vieni, andiamo.": "Son! Come on, let's go.",
"Messa": "Mass",
"Siediti ([interagisci])": "Sit down ([interagisci])",
"(Prova) [L]: salta la messa": "(Test) [L]: skip the mass",
"Alzati ([muoviti])": "Stand up ([muoviti])",
"Vai alla macchina": "Go to the car",
"calcia il sasso": "kick the stone",
"Segui la mamma (Cose te lo devo dire io? Ritardato!)": "Follow Mom (What, do I have to spell it out for you? Moron!)",
"Siediti (Cazzo è una messa siediti)": "Sit down (It's a fucking mass, sit down)",
"Ascolta la messa (Nessun telefono, te la sorbisci tutta)": "Listen to the mass (No phone, you're sitting through the whole thing)",
"Esci dalla chiesa ( Dai andiamo via da questi Bifolchi)": "Leave the church (Come on, let's get away from these hicks)",
"Vai alla macchina ( Chop chop)": "Go to the car (Chop chop)",
"CAPITOLO 1": "CHAPTER 1",
"La Chiesa": "The Church",
"...": "...",
# ---------------------------------------------------------------- capitolo 2
"Ehi, campione!": "Hey, champ!",
"Leone hai visto chi è tornato?": "Leone, look who's back!",
"Gioca pure con il cane, io devo andare a parlare con papà di sopra.": "Go play with the dog. I need to talk to your dad upstairs.",
"Devi dirmi quando lo porti, non lo puoi portare di nascosto.": "You have to tell me when you take him. You can't sneak him out.",
"Non qui. Di sopra.": "Not here. Upstairs.",
"Ogni volta la stessa storia, Cazzo!.": "Same fucking story every time!",
"Uffa... Stupida palla, vado dentro.": "Ugh... Stupid ball. I'm going inside.",
"Minchia che nuvoloni... torno dentro.": "Holy shit, look at those clouds... I'm going back in.",
"Marilù! Marilù, apri!": "Marilù! Marilù, open up!",
"Ragazzo! Dov'è mamma?": "Kid! Where's your mom?",
"Figliolo, chi è?... Oh, sei tu, Jeff.": "Son, who is it?... Oh, it's you, Jeff.",
"Dov'è Marilù? Devo parlarle, subito.": "Where's Marilù? I need to talk to her, right now.",
"Che diavolo succede, Jeff?": "What the hell is going on, Jeff?",
"Che succede?": "What's going on?",
"Dobbiamo andare, il pastore a chiamato... è successo Marilù, è successo!.": "We have to go, the pastor called... it happened, Marilù, it happened!",
"Cosa!?": "What!?",
"Dobbiamo andare, Il pastore l'aveva detto.": "We have to go. The pastor said so.",
"Vado a preparare la roba per me e per il figlio.": "I'm going to pack our things, mine and the boy's.",
"Giustino... se vuoi venire anche tu... vieni, ma non intralciarci.": "Giustino... if you want to come too... come, but don't get in our way.",
"Jeff Jeff Jeff... che stai dicendo?!": "Jeff, Jeff, Jeff... what are you saying?!",
"Sta succedendo Giustino, tranquillo noi siamo pronti!.": "It's happening, Giustino. Relax, we're ready!",
"NO!... è una pazzia dai!... Vi sta solo prendendo per il culo!.": "NO!... come on, this is insane!... He's just fucking with you!",
"Non c'è tempo, ho vieni o rimani indietro.": "There's no time. Either you come, or you stay behind.",
"Vattene da casa mia!.": "Get out of my house!",
"No!, Marilù è tuo figlio vengono con me!.": "No! Marilù and your son are coming with me!",
"CAZZO JEFF! VATTENE DA CASA MIA! PORCA PUTTANA!": "FUCK, JEFF! GET OUT OF MY HOUSE! GODDAMMIT!",
"Hey... Calmati.": "Hey... Calm down.",
"CAZZO NON MI DIRE DI CALMARMI STRONZO DI MERDA!": "DON'T YOU FUCKING TELL ME TO CALM DOWN, YOU PIECE OF SHIT!",
"Giustino... adra tutto bene se vieni con noi.": "Giustino... everything will be fine if you come with us.",
"Giustino... Tesoro, guardami.": "Giustino... Honey, look at me.",
"Va tutto bene. Posa la pistola.": "It's okay. Put the gun down.",
"CAZZO NON VA TUTTO BENE! TU è QUELLA TUA STUBIDA CHIESA!": "IT'S NOT FUCKING OKAY! YOU AND YOUR STUPID CHURCH!",
"HAI ROVINATO QUESTA FAMIGLIA PER ANNI!": "YOU'VE BEEN RUINING THIS FAMILY FOR YEARS!",
"ORA VATTENE CAZZO!!": "NOW GET THE FUCK OUT!!",
"Possiamo parlarne, posa la pistola.": "We can talk about this. Put the gun down.",
"Giustino, so che non ci credi ma sta succedendo noi....": "Giustino, I know you don't believe it, but it's happening, we...",
"CAZZO BASTA! BASTA!!.": "FUCKING ENOUGH! ENOUGH!!",
"SEI UN PEZZO DI MERDA!, VUOI MUORIRE BRUTTO COGLIONE?!!!": "YOU PIECE OF SHIT! YOU WANNA DIE, YOU FUCKING ASSHOLE?!!!",
"Andiamo... adiamo via da qui.": "Come on... let's get out of here.",
"Casa": "Home",
"Prendi la palla e giocaci con Leone  ([interagisci])": "Pick up the ball and play with Leone  ([interagisci])",
"Leone vuole giocare: prendi la palla dalla sua bocca  ([interagisci])": "Leone wants to play: take the ball from his mouth  ([interagisci])",
"Lanciala dove guardi  ([interagisci])": "Throw it where you're looking  ([interagisci])",
"Entra in casa": "Go inside",
"Siediti sul divano ([interagisci])": "Sit on the couch ([interagisci])",
"Gioca con Leone (Ohh, ma quanto e carino <3)": "Play with Leone (Aww, isn't he cute <3)",
"Entra in casa (Non entrate in quella casa.. Cit)": "Go inside (Don't go into that house... quote)",
"Guarda i cartoni sul divano, o gira per casa (Guarda i cartoni lobotomizzato del cazzo!)": "Watch cartoons on the couch, or wander around the house (Watch your cartoons, you lobotomized fuck!)",
"Qualcuno bussa alla porta (Che famo i maleducati?)": "Someone's knocking at the door (What, we're gonna be rude?)",
"Sto fuori ancora un po": "I'll stay out a little longer",
"Meglio restare in casa": "Better stay inside",
"Il cancelletto è chiuso": "The baby gate is closed",
"Prendi la palla": "Pick up the ball",
"Prendi la palla dalla bocca": "Take the ball from his mouth",
"Apri il cassetto": "Open the drawer",
"Chiudi il cassetto": "Close the drawer",
"Siediti sul divano": "Sit on the couch",
"CAPITOLO 2": "CHAPTER 2",
"La casa dolce casa": "Home sweet home",
# ---------------------------------------------------------------- capitolo 3
"Non ci vengo con te!.": "I'm not going with you!",
"Dai devi fare solo finta di essere la mia ragazza, drink gratis!.": "Come on, you just have to pretend to be my girlfriend. Free drinks!",
"No! No! NO! Se poi pensano sia vero?.": "No! No! NO! What if they think it's real?",
"Chiessene ti mollo appena finisce la festa.": "Who cares? I'll dump you as soon as the party's over.",
"Sono io che ti mollo stronzo.": "I'm the one dumping you, asshole.",
"Dovrebbe andare, drink gratis sono rari.": "You should go. Free drinks are hard to come by.",
"Visto lo dice anche un saggio.": "See? Even a wise man says so.",
"Cazzo era?.": "What the fuck was that?",
"Non ci distraiamo ci vieni quindi?.": "Don't change the subject. So, you coming?",
"Vai ha controllare che non siano topi, che solo al pensiero.": "Go check it's not rats. Just thinking about it...",
"Ok ok ma tu vieni alla festa.": "Okay, okay, but you're coming to the party.",
"Ci penso.": "I'll think about it.",
"Controlla bene, non voglio trovare sorprese!.": "Check properly, I don't want any surprises!",
"Vado, vado...": "Going, going...",
"Interrompiamo la programmazione per un'edizione straordinaria.": "We interrupt our programming for a special report.",
"Un... un... Mostro è comparso a Chicago.": "A... a... monster has appeared in Chicago.",
"Non sappiamo come sia possibile, ma le autorità dicono di allontanarsi subito da Chicago.": "We don't know how this is possible, but the authorities are urging everyone to leave Chicago immediately.",
"Ripeto allontanatevi subito da.....": "I repeat, get away from.....",
"No... no... no....": "No... no... no...",
"CAZZO!!!": "FUCK!!!",
"Mike?! MIKE!": "Mike?! MIKE!",
"Resta qui!.": "Stay here!",
"Forse dovrei... forse non dovrei...": "Maybe I should... maybe I shouldn't...",
"Ti avevo detto di non muoverti!": "I told you not to move!",
"Dietro di me! Stai dietro di me!": "Behind me! Stay behind me!",
"No...": "No...",
"Andiamo, via!": "Come on, go!",
"MERDA!": "SHIT!",
"Mike NOOOO!!!": "Mike NOOOO!!!",
".....": ".....",
"Non avvicinatevi!!": "Stay back!!",
"Aspetta in fila col papà ( Quindi ne parliamo di cosa è successo?)": "Wait in line with Dad (So, are we gonna talk about what happened?)",
"Il papà ha detto di non muoverti (Scusa... ma ora non puoi tipo scappare?)": "Dad said not to move (Sorry... but can't you, like, run away now?)",
"Meglio di no": "Better not",
"È chiusa": "It's locked",
"Solo personale": "Staff only",
"CAPITOLO 3": "CHAPTER 3",
"La stazione": "The Gas Station",
# ---------------------------------------------------------------- capitolo 4
"Dai... dai, cazzo...": "Come on... come on, dammit...",
"Cazzo cazzo cazzo!": "Fuck, fuck, fuck!",
"Cos'era...?": "What was that...?",
"Non... non guardare!.": "Don't... don't look!",
"Figliolo... guarda a me.": "Son... look at me.",
"Io... io ho sbagliato...": "I... I was wrong...",
"La mamma ora è in un posto... migliore.": "Mom is in a... better place now.",
"Io... non... voglio che....": "I... don't... want them to...",
"Chiudi gli occhi, figliolo. Chiudi gli occhi.": "Close your eyes, son. Close your eyes.",
"No DIO no... Dio, non ci riesco...": "No, GOD, no... God, I can't do it...",
"Io... io....": "I... I...",
"No... no, no...": "No... no, no...",
"Scusami... scusami, figliolo...": "I'm sorry... I'm so sorry, son...",
"Ho fatto tutto sbagliato. Tutto.": "I got everything wrong. Everything.",
"Ti voglio bene. Ti voglio tanto bene.": "I love you. I love you so much.",
"Senti...?": "You hear that...?",
"Sono i soldati... sono i soldati! Siamo salvi, figliolo! Siamo salvi!": "It's the soldiers... it's the army! We're saved, son! We're saved!",
"Grazie... grazie. Dio vi benedica...": "Thank you... thank you. God bless you...",
"Mi dispiace.": "I'm sorry.",
"Cosa...": "What...",
"Papà...": "Dad...",
"Due civili. Neutralizzati.": "Two civilians. Neutralized.",
"Ricevuto. Procedete come da ordini. Bruciate tutto.": "Copy that. Proceed as ordered. Burn everything.",
"Ricevuto.": "Copy.",
"CAPITOLO 4": "CHAPTER 4",
"La strada": "The Road",
"Grazie per aver giocato.": "Thank you for playing.",
"La storia continuerà?.": "To be continued?",
}

HEADER = """#####################################################################
#   VERSIONE INGLESE — {title}
#####################################################################
#
# Questi sono i dialoghi in INGLESE (si usano quando nel gioco la lingua è
# English). Il file italiano è in Resources/Dialoghi, con le stesse CHIAVI.
#
# Si modifica come quello italiano, col Blocco note. Si traduce SOLO il testo
# dopo i due punti (le battute) o dopo l'uguale (le scritte). Restano uguali:
#   - le CHIAVI e i TIPI;
#   - i nomi dei personaggi (Marilù, Giustino, il figliolo...);
#   - le azioni tra parentesi quadre: [interagisci] [muoviti] [L]...
#   - nel sermone le righe (la gente ride) (applauso) (silenzio 3 secondi).
# I promemoria (SONO, CONTESTO) restano in italiano.
#
# ATTENZIONE: Tools/Lingue/dialoghi_messa_en.py riscrive questo file da capo
# (dalle traduzioni scritte nello script). Se lo rilanci, le modifiche fatte
# qui a mano si perdono: mettile anche nello script.
#
#####################################################################

"""

def translate_file(name):
    src = open(os.path.join(SRC, name), encoding="utf-8").read().replace("\r", "")
    out, missing = [], []
    kind, in_dialogue, header_done = None, False, False
    lines = src.split("\n")
    # salta l'intestazione italiana (il primo blocco di commenti)
    i = 0
    while i < len(lines) and (lines[i].startswith("#") or lines[i].strip() == ""): i += 1
    title = NAMES[name][:-4]
    for line in lines[i:]:
        s = line.strip()
        up = s.upper()
        if s.startswith("#") or s.startswith("===") or s.startswith("---") or not s:
            out.append(line); continue
        if up.startswith("CHIAVE:"): in_dialogue = False; kind = None; out.append(line); continue
        if up.startswith("TIPO:"): kind = s[5:].strip().lower(); out.append(line); continue
        if up.startswith("SONO:") or up.startswith("CONTESTO:"): out.append(line); continue
        if up.startswith("DIALOGO:") or up.startswith("TESTI:"): in_dialogue = True; out.append(line); continue
        if not in_dialogue: out.append(line); continue
        if kind and kind.startswith("testi"):
            if "=" in s:
                k, v = s.split("=", 1)
                v = v.strip()
                if v and v not in TR: missing.append(v)
                out.append(f"{k.strip()} = {TR.get(v, v)}" if v else line)
            else: out.append(line)
            continue
        if s.startswith("(") and s.endswith(")"): out.append(line); continue
        c = s.find(":")
        if c <= 0: out.append(line); continue
        who, said = s[:c], s[c + 1:].strip()
        if said and said not in TR: missing.append(said)
        out.append(f"{who}: {TR.get(said, said)}")
    os.makedirs(DST, exist_ok=True)
    open(os.path.join(DST, NAMES[name]), "w", encoding="utf-8").write(HEADER.format(title=title.upper()) + "\n".join(out).rstrip() + "\n")
    return missing

def main():
    allmissing = []
    for name in NAMES:
        if not os.path.exists(os.path.join(SRC, name)): continue
        m = translate_file(name)
        if m: allmissing += [(name, x) for x in m]
        print("scritto", NAMES[name])
    if allmissing:
        print("\nSENZA TRADUZIONE (restano in italiano nel file inglese):")
        for n, x in allmissing: print(f"  {n}: {x}")

if __name__ == "__main__":
    main()
