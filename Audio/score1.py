# A thin arc audible before the destructive beat. Dry point of contact
# with a short lateral spray, leaving room for the next cast.
if not selected or "Cinderbrand" in selected:
 for i,tag in enumerate(['','B','C']):
    s=master('Cinderbrand/Draw'+tag,.55,.465,.39,.72,.55)
    g=env(t,0,0,.08,.25,.18,.27,.327,.7,.398,1,.437,.06,.5,0)
    y+=g*(.43*air(.55,1710,6790)+.37*formant(t,850+460*ease(t/.41))+.44*choral(t,428+57*ease(t/.4))+.25*plume(.55,239,4860))
    add(y,.031,shell(.312,955+55*i,'slate',.047,.64),.12)
    add(y,.136,shell(.31,1188+i*25,'lip',.094,.53)[::-1]*ease((.31-time(.31))/.026),.48)
    fracture(y,.19,12,.209,.68,.118)
    finish(s)
    s=master('Cinderbrand/Strike'+tag,1.39,.84,.32,1.03,.61)
    hit(.001,(shock(.33,U(102,131),.001,.052,.86),.68),(shell(.36,670+42*i,'ceramic',.048),.35))
    add(y,.008,skim(.075,4100,1970,.08),.34)
    add(y,.014,plume(.69,241,6400,2)*np.exp(-time(.69)*8),.85)
    add(y,.047,shell(.64,294,'slate',.147,.65),.305)
    fracture(y,.015,12,.212,.7,.33,1.38)
    add(y,.015,air(.72,2800,11400)*ease(time(.72)/.023)*np.exp(-time(.72)*6)*(.67+.5*drift(time(.72),26)),.84)
    ember(y,.064,.47,20,.135)
    finish(s)
if not selected or "Quench" in selected:
 s=master('Quench/Intake',.8,.54,.19,.68,.6)
 add(y,0,skim(.51,2360,1060,.07),.52)
 y+=plume(.8,182,4050)*ease(t/.051)*np.exp(-t*3.85)*.64
 add(y,.019,shell(.51,290,'lip',.115,.47),.49)
 finish(s)
 s=master('Quench/Pull',1.38,.67,.17,.7,.65)
 # Three separate tongues of flame drawn silently out of the last attack.
 for pos,w,level in [(.005,.74,.6),(.21,.783,.77),(.345,.823,1)]:
    a=time(w)
    x=a/w
    g=env(x,0,0,.19,.27,.46,.44,.85,.94,.973,1,1,0)
    jet=(.58*formant(a,2190*2.**(-3.58*ease(x)),.36)+.49*plume(w,98,1883)+.22*current(a,335-191*ease(x),.52))
    add(y,pos,g*jet,level)
 ember(y,.02,.75,25,.29)
 # The final curl narrows instead of resolving to a full-size hit.
 add(y,.706,skim(.463,800,3150,.18),.28)
 finish(s)
 s=master('Quench/Seal',1.25,.765,.24,.91,.68)
 hit(.003,(shock(.45,80,.003,.102,.38),1),(shell(.58,209,'lip',.108),.37))
 add(y,.011,skim(.135,2550,290),.87)
 fracture(y,.016,12,.083,.53,.52)
 add(y,.056,air(.78,3270,10300)*ease(time(.78)/.058)*np.exp(-time(.78)*6),.49)
 finish(s)
 s=master('Quench/Cinder',2.53,.36,.36,1.56,1.2)
 y+=air(2.53,1800,9800)*np.exp(-t*2.27)*ease(t/.063)*(.66+.27*drift(t,6))
 y+=.29*choral(t,228-62*ease(t/1.48))*np.sin(ease(t/2.42)*pi)
 ember(y,.0,1.72,45,.28)
 finish(s)
if not selected or "Hearth" in selected:
 for rising in (False,True):
    s=master('Hearth/'+('Lift' if rising else 'Settle'),3.18,.47 if rising else .57,.43,2.23,1.18)
    f=196 if rising else 147
    y+=.55*choral(t,f*(1+(.109*ease((t-.18)/1.72) if rising else .127*np.exp(-t*9))))*env(t,0,0,.22,.66,.59,.87,1.3,.53,2.41,.135,3.15,0)
    add(y,0,skim(.95,780 if rising else 1120,1300 if rising else 560,.18),.24)
    for j,(delay,p) in enumerate([(.035,2.007),(.197,3.012),(.456,4.086)]):
        a=time(2.32)
        stem=shell(2.32,f*p,'lip',.69 if not rising else .43,.31,.0018)*ease(a/(.014+j*.047))
        if rising:stem=stem[::-1]*ease((2.32-a)/.43)
        add(y,delay if not rising else .045,stem,(.55-.1*j) if not rising else .16)
    if not rising:
        add(y,.424,shock(.69,97,.022,.14,0),.38)
        add(y,.49,plume(1.64,210,2200)*np.exp(-time(1.64)*2.6)*ease(time(1.64)/.035),.28)
    ember(y,.15,1.54,8,.049)
    finish(s)
if not selected or 'Temper' in selected:
 s=master('Temper/Kindle',1.03,.64,.204,1.04,.76)
 add(y,0,skim(.5,1220,2410,.3),.35)
 add(y,.02,shock(.46,84,.006,.097,.28),.45)
 fracture(y,.028,17,.34,.71,.22)
 y+=plume(1.03,135,4150,1.22)*env(t,0,0,.068,.63,.24,.32,.444,.77,.82,0)
 finish(s)
 s=master('Temper/Bind',2.67,.69,.39,1.97,.93)
 for on,k,sz in [(.0,147,.67),(.072,221,.58),(.182,295,.49)]:
    add(y,on,shell(1.48,k,'bar',.37,.4,.005),sz)
    add(y,on,skim(.196,1770,730),.21)
 y+=choral(t,147*(1-.23*np.exp(-t*8)))*env(t,0,0,.131,.56,.46,.74,1.04,.3,2.34,0)
 add(y,.17,plume(1.2,125,3500,.8)*ease(time(1.2)/.085)*np.exp(-time(1.2)*3.7),.71)
 finish(s)
 for tag in ('','B','C'):
    s=master('Temper/Stress'+tag,1.24,.40,.36,.89,.77)
    hit(.003,(shell(.927,U(263,301),'lip',.195,.39),.41),(skim(.198,1870,1230,.02),.24))
    add(y,.007,air(.5,2600,8750)*ease(time(.5)/.016)*np.exp(-time(.5)*9),.69)
    ember(y,.032,.52,21,.35)
    finish(s)
 s=master('Temper/Release',2.37,.46,.41,1.8,.83)
 y+=choral(t,221-75*ease((t-.09)/1.22))*ease(t/.168)*np.exp(-t*1.63)
 add(y,.04,skim(.97,1820,1010),.25)
 ember(y,.014,1.19,20,.19)
 finish(s)

