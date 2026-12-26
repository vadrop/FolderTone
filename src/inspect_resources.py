import os,sys,struct,io,math,json
from pathlib import Path
from PIL import Image,ImageDraw
import numpy as np
root=Path(os.environ['LOCALAPPDATA'])/'FolderToneResource'
def load_pe(path):
 d=Path(path).read_bytes()
 pe=struct.unpack_from('<I',d,60)[0]
 n,sz=struct.unpack_from('<H12xH',d,pe+6)
 opt=pe+24; magic=struct.unpack_from('<H',d,opt)[0]
 rva=struct.unpack_from('<I',d,opt+(112 if magic==523 else 96)+16)[0]
 secs=[]
 for i in range(n):
  _,vs,va,rs,rp=struct.unpack_from('<8sIIII',d,opt+sz+40*i);secs.append((va,max(vs,rs),rp))
 def ofs(v):
  return next(rp+v-va for va,vs,rp in secs if va<=v<va+vs)
 b=ofs(rva);resources={}
 def ent(o,k):
  nn,ni=struct.unpack_from('<HH',d,b+o+12)
  for i in range(nn+ni):
   a,v=struct.unpack_from('<II',d,b+o+16+8*i)
   if a&0x80000000:
    p=b+(a&0x7fffffff);ln=struct.unpack_from('<H',d,p)[0];a=d[p+2:p+2+ln*2].decode('utf-16-le')
   if v&0x80000000:ent(v&0x7fffffff,k+(a,))
   else:
    addr,l=struct.unpack_from('<II',d,b+v);resources[k+(a,)]=d[ofs(addr):ofs(addr)+l]
 ent(0,());return resources
def ico_group(res,k,raw):
 n=struct.unpack_from('<H',raw,4)[0]
 entries=[]
 for i in range(n): 
  w,h,nc,z,p,bpp,l,rid=struct.unpack_from('<BBBBHHIH',raw,6+14*i)
  val=res.get((3,rid,k[2])) or next((v for a,v in res.items() if a[:2]==(3,rid)),None)
  if val:entries.append((w,h,nc,z,p,bpp,len(val),rid,val))
 return entries
def as_image(entry):
 w,h,nc,z,p,bpp,l,rid,val=entry
 raw=struct.pack('<HHHBBBBHHII',0,1,1,w,h,nc,z,p,bpp,l,22)+val
 return Image.open(io.BytesIO(raw)).convert('RGBA')
def sheet(prefix,items):
 for a in range(0,len(items),84):
  page=items[a:a+84]
  out=Image.new('RGB',(8*112,math.ceil(len(page)/8)*112),(238,238,238))
  pen=ImageDraw.Draw(out)
  for i,(key,im) in enumerate(page):
   p=(i%8*112,i//8*112);im.thumbnail((78,78),Image.Resampling.LANCZOS);out.paste(im,(p[0]+(112-im.width)//2,p[1]+5+(78-im.height)//2),im)
   pen.text((p[0]+6,p[1]+88),str(key)[:18],fill=(10,10,10));pen.text((p[0]+6,p[1]+100),str(im.size),fill=(70,70,70))
  out.save(root/f'{prefix}-{1+a//84}.png')
if __name__=='__main__':
 for name in ['imageres','shell32']:
  p=Path(os.environ['WINDIR'])/'SystemResources'/(name+'.dll.mun')
  r=load_pe(p)
  from collections import Counter
  print(name,Counter(x[0] for x in r))
  groups=[]; bitmaps=[]
  for k,v in r.items():
   if k[0]==14:
    try:
     candidates=ico_group(r,k,v); e=max(candidates,key=lambda e:(e[0] or 256)*(e[1] or 256));im=as_image(e); groups.append((k[1],im))
    except Exception as e: print('err',k,str(e)[:80])
   elif v.startswith(b'\x89PNG\r\n\x1a\n') and k[0]!=3:
    try:im=Image.open(io.BytesIO(v)).convert('RGBA');bitmaps.append((f'{k[0]}:{k[1]}',im))
    except:pass
  sheet(name+'-group',groups);sheet(name+'-png',bitmaps)
  print(name,'groups',len(groups),'png',len(bitmaps))
