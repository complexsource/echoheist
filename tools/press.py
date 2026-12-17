"""Prepare a private media review kit from the actual Build 33 Unity captures."""
import argparse
from pathlib import Path
import struct
import subprocess
import zipfile


def check(ok, detail):
    if not ok:
        raise ValueError(detail)


def pack(media, output, ffmpeg):
    root = Path(__file__).resolve().parents[1]
    pictures = {}
    for layout, size in [('hd', (1920,1080)), ('wide', (2868,1320))]:
        for name in ['home', 'network'] + [f'route{i}' for i in range(5)]:
            pictures[layout+'/'+name+'.png'] = size
    for i in range(5):
        pictures[f'hd/action{i}.png'] = (1920,1080)
    pictures['Feature.png'] = (1024,500)
    pictures['Card.png'] = (1920,1080)
    for name, dims in pictures.items():
        with (media/name).open('rb') as pic:
            header = pic.read(24)
        check(header[:8] == b'\x89PNG\r\n\x1a\n' and struct.unpack('>II',header[16:]) == dims, name)

    trailer = media/'Echo-Heist.mp4'
    run = subprocess.run([ffmpeg,'-nostdin','-v','error','-xerror','-threads','2','-i',trailer,
                          '-map','0:v:0','-map','0:a:0','-progress','pipe:1','-f','null','-'],
                         check=True, stdout=subprocess.PIPE, text=True)
    counts = [int(s[6:]) for s in run.stdout.splitlines() if s.startswith('frame=')]
    check(counts and counts[-1] == 600, 'Expected 600 decoded frames')
    # No footage of setup, user input, authentication, QA errors or test accounts.
    with zipfile.ZipFile(output,'x',compression=zipfile.ZIP_STORED) as z:
        for name in pictures:
            z.write(media/name,name)
        z.write(trailer,trailer.name)
        for doc in ('STORE-33.md','LAUNCH-MARKETS.md'):
            z.write(root/'docs'/doc,doc)
        z.writestr('READ-ME.txt',
                   'Echo Heist 1.0.0 (33) | CXSOURCE | Private review only\n'
                   'Web player screenshots at two display sizes. Confirm the final signed apps before use.\n'
                   'route0 to route4 show district entries. action0 to action4 show finales in practice.\n'
                   'The promo uses recorded gameplay with the original Neon Heights score.\n'
                   'See STORE-33.md for listing copy, review steps, privacy and rating notes.\n')
    with zipfile.ZipFile(output) as z:
        check(z.testzip() is None,'Corrupt press kit')
    print('PASS',len(pictures),'images and 600 frames with audio in',output)


if __name__ == '__main__':
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument('--media',type=Path,default=Path('Builds/Store33'))
    parser.add_argument('--ffmpeg',default='ffmpeg')
    parser.add_argument('output',type=Path)
    args = parser.parse_args()
    pack(args.media, args.output, args.ffmpeg)
