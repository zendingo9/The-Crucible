if not selected or 'Crimson' in selected:
 for tag in ('','B'):
    s=master('Crimson/Intake'+tag,.756,.62,.26,.85,.77)
    g=env(t,0,0,.051,.32,.124,.23,.293,.83,.362,1,.387,.22,.586,0)
    y+=g*(.32*current(t,201+56*ease(t/.36),.89)+.42*plume(.756,152,4010,1.62)+.37*air(.756,2010,7900))
    add(y,.04,skim(.35,1090,2560,.08),.22)
    add(y,.377,shock(.34,79,.002,.064,.53),.59)
    fracture(y,.36,14,.129,.72,.29)
    finish(s)
 s=master('Crimson/GoldTone',3.72,.62,.26,1.2,.83,.63)
 # Beating fundamental and a much faster corona. Movement comes
 # from amplitude flutter. The beam feeds LanceIntensity to the SoundDef.
 f=93.1+drift(t,4)*.67
 beta=.5+.4*drift(t,7)
 g=.79+.13*np.sin(t*2*pi*16.6+drift(t,13))+.08*drift(t,33)
 y+=g*(.48*current(t,f,beta*2.24,.009)+.32*choral(t,f*2.007)+.43*plume(duration,88,2900,1.8))
 y+=g**2*(.18*formant(t,920+210*drift(t,8))+.12*air(duration,1500,6750))
 fracture(y,0,66,duration,.87,.11,1.07)
 y+=.18*current(t,f*4.02,1.84,.003)*(.7+drift(t,5)*.27)
 finish(s)
 for suffix in ('','B','C'):
    s=master('Crimson/GoldHit'+suffix,1.065,.78,.26,.95,1.02)
    hit(.001,(shock(.61,U(87,109),.0013,.072,.69),.72),(shell(.43,U(263,315),'ceramic',.087,.61),.40))
    add(y,.004,skim(.116,3910,1050,.52),.68)
    add(y,.001,air(.29,1130,6740)*np.exp(-time(.29)*21),1.24)
    add(y,.018,plume(.53,182,3910,1.97)*np.exp(-time(.53)*7.84),.85)
    fracture(y,.008,25,.226,1.04,.45,1.37)
    ember(y,.057,.364,26,.19)
    finish(s)
 # Short downward release at the fourth damage event.
 s=master('Crimson/Close',1.93,.74,.45,1.69,1.16)
 add(y,.001,shock(.83,53,.003,.166,.21),.89)
 y+=.64*plume(duration,77,2720,.93)*ease(t/.006)*np.exp(-t*3.93)
 y+=.45*current(t,141-48*ease(t/.21),1.78)*ease(t/.013)*np.exp(-t*6.15)
 ember(y,.025,1.23,66,.37)
 finish(s)
if not selected or 'Prominence' in selected:
 s=master('Prominence/Draw',1.19,.62,.26,1,.77)
 y+=(.39*current(t,150+15*ease(t/.69),.67,.009)+.25*choral(t,292)+.48*air(duration,390,1720))*env(t,0,0,.111,.42,.217,.21,.672,1,.739,.06,.85,0)
 add(y,.02,shock(.43,84,.004,.102,.4),.33)
 add(y,.225,skim(.486,1694,2900),.42)
 ember(y,.027,.588,33,.21)
 finish(s)
 for tag in ('','B'):
    s=master('Prominence/Uncoil'+tag,2.721,.76,.32,1.87,1.18)
    # A hot curling sail. Three billows with an overlapping, rising edge.
    hit(.002,(shock(.81,66,.006,.163,.34),.81),(skim(.21,1920,602),.48))
    y+=.69*plume(duration,86,3700,.8)*env(t,0,0,.031,.96,.418,.47,.91,.86,1.133,.55,1.5,.88,1.88,.21,2.45,0)
    for j,on in enumerate([.01,.364,.954]):
        w=.966-.072*j
        a=time(w)
        g=np.sin(pi*a/w)**2
        add(y,on,g*(.55*plume(w,158,6900,1.4)+.37*formant(a,1520-810*ease(a/w))+.18*choral(a,166+j*18)),1.04+.11*j)
    fracture(y,.115,123,1.853,1.37,.32,.85)
    ember(y,.25,1.91,132,.35)
    finish(s)
    s=master('Prominence/Crown'+tag,2.46,.87,.375,2.06,1.31)
    add(y,0,skim(.296,820,3260),.59)
    hit(.129,(shock(1.29,58,.004,.28,.78),1),(plume(1.352,106,7220,.77)*np.exp(-time(1.352)*3.33),1.31))
    add(y,.218,shock(.55,71,.009,.182,.48),.57)
    fracture(y,.146,82,.83,1.42,.45,1.38)
    ember(y,.251,1.434,116,.33)
    finish(s)
 for tag in ('','B','C','D'):
    s=master('Prominence/Impact'+tag,.714,.66,.18,.56,.74)
    hit(.001,(shock(.36,U(119,174),.002,.049,.91),1),(shell(.219,390,'slate',.038),.41))
    fracture(y,.003,13,.16,.87,.45)
    finish(s)
 s=master('Prominence/Ash',2.62,.47,.437,1.7,1.08)
 y+=.64*plume(duration,190,6550,.72)*np.exp(-t*2.67)*ease(t/.064)
 y+=.25*choral(t,214-23*ease(t/1.83))*np.sin(pi*t/2.62)*np.exp(-t*1.12)
 ember(y,.01,1.72,88,.33)
 finish(s)
if not selected or 'Caldera' in selected:
 s=master('Caldera/Ignition',3.43,.89,.41,2.74,1.51)
 # First contact at age 24. Leave room in the low register for the rupture.
 g=env(t,0,0,.06,.26,.219,.61,.328,.98,.373,.069,.377,0)
 y+=g*(.7*choral(t,147.09)+.78*plume(duration,100,2570,.7)+.33*current(t,225+36*ease(t/.32),.99))
 add(y,.015,skim(.364,765,3480),.48)
 hit(.374,(shock(1.39,61,.002,.281,.73),1.35),(shell(1.36,95,'slate',.25),.58))
 add(y,.391,plume(2.17,81,4990,.88)*np.exp(-time(2.17)*2.1),1.26)
 for j in range(9):
    add(y,.418+.051*j,shock(.774,U(58,132),.005,.107,.41),U(.18,.64))
 fracture(y,.393,126,1.68,1.88,.46,1.41)
 ember(y,.538,1.84,108,.37)
 finish(s)
 s=master('Caldera/Rupture',4.78,.964,.485,3.43,1.89)
 add(y,0,plume(.143,145,3780,.91)*ease(time(.143)/.095),.46)
 # Wide, staggered rock front, bright crack first, long pressure tail.
 hit(.141,(shock(1.93,46,.002,.421,1.17),1.49),(shock(.608,100,.001,.118,.86),.65))
 add(y,.151,air(.662,560,7700)*np.exp(-time(.662)*8.72),1.39)
 add(y,.169,plume(3.96,49,3410,.54)*np.exp(-time(3.96)*1.57),1.92)
 for j,pos in enumerate([.167,.192,.248,.34,.43,.595,.771,1.01,1.176,1.714,1.962,2.41]):
    hit(pos,(shock(1.294,U(44,88),U(.001,.007),U(.135,.297),U(.24,1.3)),U(.48,1.05)*np.exp(-pos*.77)),(shell(.76,U(89,225),'slate',.171),.32*np.exp(-pos)))
 y+=.5*air(duration,39,105)*env(t,0,0,.15,0,.19,1,1.09,.67,1.48,.31,1.8,.54,3.89,.0)
 fracture(y,.153,164,1.66,1.63,.59,1.57)
 ember(y,.266,2.96,166,.48)
 finish(s)
 s=master('Caldera/Column',7.34,.745,.305,2.64,1.57,.925)
 # This remains alive until collapse, including the quiet space between stages.
 g=.87+.13*drift(t,1.5)+.055*np.sin(t*11+.8*drift(t,1))
 y+=g*(.62*air(duration,47,125)+.84*plume(duration,72,3250,.72)+.237*current(t,74,.57,.024)+.226*choral(t,110.3,.027))
 y+=g**2*.187*air(duration,1360,5790)*(.71+.34*drift(t,5))
 for j in range(34):
    pos=U(.0,duration)
    add(y,pos,shock(.86,U(54,148),U(.007,.03),U(.089,.198),.49),U(.24,.61))
 fracture(y,0,221,duration,1.23,.27)
 ember(y,0,duration,542,.33)
 finish(s)
 s=master('Caldera/Collapse',3.81,.814,.49,2.74,1.81)
 # Negative space after the cutoff makes the remaining scorch sound small.
 hit(.001,(shock(.967,52,.009,.193,.21),.71),(shell(1.3,91,'slate',.241),.28))
 add(y,.013,plume(.98,86,1890,.82)*np.exp(-time(.98)*4.37),.92)
 y+=.36*air(duration,2060,9800)*ease(t/.184)*np.exp(-t*1.78)
 y+=.43*choral(t,145.94-21*ease(t/2.47),.021)*ease(t/.208)*np.exp(-t*.91)
 fracture(y,.086,49,1.33,1.21,.21,1.51)
 ember(y,.138,2.73,104,.25)
 finish(s)

