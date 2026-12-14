# The Core is an assembly of articulated plates, not the sheet at ground level.
def clack(pos,f,size=1,gain=1,dead=.13):
    hit(pos,(shell(.69*size,f,'slate',dead,.97),.63*gain),(shock(.148*size,f*.75,.001,.036,.87),.41*gain))
    add(y,pos+.011*size,shell(.436*size,f*1.443,'ceramic',dead*.38,.87),.36*gain)
    fracture(y,pos+.0006,5,.065*size,1.28*size,.29*gain)
if not selected or 'OC' in selected:
 for suffix in ('','B'):
    s=master('OC/Form'+suffix,2.63,.86,.36,1.6,1.23)
    add(y,0,plume(.67,60,1100)[::-1]*ease(time(.67)/.22)*ease((.67-time(.67))/.21),.65)
    add(y,.018,skim(.44,750,2350,.38),.36)
    y+=choral(t,109.91-12*np.exp(-t*8))*env(t,0,0,.22,.36,.49,.84,.69,.27,1.73,0)
    for i,(on,f) in enumerate([(.024,310),(.18,261),(.273,188),(.362,334),(.498,149)]):
        clack(on,f*U(.96,1.04),1.15,.65+i*.08)
    hit(.501,(shock(1.2,55,.003,.23,.31),1.08),(shell(1.51,90,'slate',.42),.65))
    ember(y,.55,1.26,53,.22)
    finish(s)
 for i,suffix in enumerate(['','B','C','D']):
    s=master('OC/Ring'+suffix,.87,.77,.18,.61,.85)
    clack(.001,U(192,241),.77,.89,.073)
    add(y,.003,shock(.36,U(92,117),.003,.067,.82),.78)
    add(y,.005,air(.28,1800,6810)*np.exp(-time(.28)*31),.38)
    add(y,.054,shell(.52,U(494,553),'bar',.082,.72),.17)
    finish(s)
 s=master('OC/Fracture',3.24,.93,.39,2.39,1.37)
 hit(0,(shock(.9,61,.002,.178,.8),1),(shell(1.1,109,'ceramic',.24),.51))
 for j,pos in enumerate([.002,.034,.054,.12,.247,.374,.563,.721,.99]):
    clack(pos,U(147,460),U(.71,1.4),.85/(1+j*.2))
 fracture(y,.01,88,1.35,1.34,.38,1.71,True)
 fracture(y,.166,49,1.6,.68,.29,1.25,True)
 y+=plume(3.24,84,4040,.65)*ease(t/.038)*np.exp(-t*3.8)
 y+=choral(t,147-41*ease(t/1.17))*ease(t/.09)*np.exp(-t*2.9)*.54
 finish(s)
 s=master('OC/Fold',1.69,.78,.28,1.35,.82)
 for j,pos in enumerate([0,.096,.187,.24,.278]):
    clack(pos,276-30*j,1,.71+j*.057,.088)
 add(y,.286,shock(.5,71,.002,.123,.23),.8)
 y+=choral(t,146.85)*ease(t/.31)*np.exp(-t*1.73)
 finish(s)
 s=master('OC/Vent',1.75,.78,.26,1.53,.9)
 clack(.001,175,1,.9)
 clack(.064,276,1,.83)
 add(y,.083,shock(.62,94,.003,.152,.42),.86)
 y+=plume(1.75,134,5670,1.75)*env(t,0,0,.08,.3,.135,.99,.224,.56,.38,.68,.86,.11,1.48,0)
 y+=air(1.75,2110,7620)*ease(t/.144)*np.exp(-t*3)*.73
 ember(y,.087,.89,44,.31)
 finish(s)
 for i,suffix in enumerate(['','B','C']):
    s=master('OC/Surge'+suffix,1.18,.84,.24,.84,.78)
    clack(.001,U(119,146),1.06,1.07,.084)
    hit(.004,(shock(.61,U(69,88),.0015,.119,.63),1.08),(shell(.42,396,'ceramic',.071),.42))
    add(y,.01,skim(.16,U(2600,3770),876),.92)
    add(y,.057,plume(.65,195,4350,1.87)*np.exp(-time(.65)*6),.94)
    ember(y,.05,.38,35,.36)
    finish(s)
 for stoke in (False,True):
    # Turbulence rides above the hot channel, underneath the tempered one.
    s=master('OC/'+('Bellows' if stoke else 'Inlay'),4.8,.59 if stoke else .52,.33,1.7,.86,.65)
    g=.8+.19*np.sin(t*3.74+.43*drift(t,2))+.16*drift(t,3)
    y+=g*(.78*choral(t,109.98 if stoke else 146.86,.016)+.28*current(t,74,1.22,.02))
    if stoke:
        y+=.8*g**2*plume(duration,126,3380,1.7)
        ember(y,.0,duration,72,.26)
    else:
        y+=.4*air(duration,158,603)*g**2
        y+=.16*choral(t,440+drift(t,1)*2)
        for pos in [.33,1.47,2.841,3.93,5.18]:
            add(y,pos,shell(.59,493,'lip',.162)*ease(time(.59)/.065),.08)
    finish(s)
 s=master('OC/Unlink',1.25,.52,.36,1.2,.74)
 clack(.0,243,.7,.39,.05)
 add(y,0,skim(.45,1130,652),.25)
 y+=choral(t,148-30*ease(t/.8))*ease(t/.06)*np.exp(-t*3.85)
 finish(s)
if not selected or 'Blackglass' in selected:
 for loose in (False,True):
    for i,suffix in enumerate(['','B']):
        name='Blackglass/'+('Thaw' if loose else 'Set')+suffix
        s=master(name,2.85 if loose else 3.32,.72 if loose else .92,.33,1.59,.88)
        # Keep the best of the old sheet's fracture spray as a quiet layer.
        with wave.open(str(Path(__file__).parent/'Dry'/(name.split('/')[1]+'.wav')),'rb') as z:
            assert z.getframerate()==rate and z.getnchannels()==1
            old=np.frombuffer(z.readframes(z.getnframes()),'<i2')/32768.
        old=band(old,515,9470)*ease((np.arange(len(old))/rate-.146)/.127)
        add(y,.007,old,.8)
        if not loose:
            hit(.012,(shock(1.03,57,.002,.202,.88),.87),(shell(.9,132,'ceramic',.262,.53),.49))
            add(y,0,plume(1.7,54,700)*np.exp(-time(1.7)*2.7),.96)
            for pos in [.053,.18,.299,.38,.465,.543,.675]:
                add(y,pos,shock(.43,U(80,195),.001,.064,1.1),U(.26,.53))
            for j in range(34):
                pos=.024+U(0,1)**1.5*.94
                add(y,pos,shell(.32,U(1260,3950),'slate',U(.016,.056),.78),U(.044,.147))
            fracture(y,.008,104,1.2,1.27,.59,1.28,True)
            fracture(y,.115,89,1.63,.59,.35,1.32,True)
            fracture(y,1.22,14,1.03,.82,.24,1.1,True)
            add(y,.35,air(1.71,3850,10500)*ease(time(1.71)/.18)*np.exp(-time(1.71)*2.9),.38)
        else:
            add(y,0,plume(1.68,89,1040)*ease(time(1.68)/.03)*np.exp(-time(1.68)*3.2),.49)
            for j in range(65):
                pos=U(.001,1.34)**2
                add(y,pos,shell(.236,U(530,2478),'ceramic',.031),U(.096,.334)*np.exp(-pos*1.37))
            fracture(y,.021,149,1.64,1.17,.46,1.43,True)
            add(y,.081,skim(.84,2538,780),.31)
            ember(y,.147,1.53,39,.11)
        finish(s)

