from pathlib import Path
for name in ["instruments","score1","score2","score3"]:
    path=Path(__file__).with_name(name+'.py')
    exec(compile(path.read_text(encoding='utf8'),str(path),'exec'))

