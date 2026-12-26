from inspect_resources import *
from ctypes import WinDLL, wintypes, byref, POINTER, c_void_p, c_int
import ctypes, shutil, threading, tempfile, hashlib, colorsys
BLUE={3,4,5,6,8,9,10,18,77,108,112,113,115,123,143,148,162,178,181,183,184,185,186,189,190,198,1001,1002,1003,1004,1005,1014,1020,1023,1038,5346}
YELLOW={73,74,129,166,174,175,1025,5303,5304,5326,5327,5339,5353,5355,5382}
SHELL_YELLOW={4,5,20,34,36,37,38,39,43,46,138,146,147,172,173,210,256,264,267,319,337,16715,16772,16781,16784,16804,16806,37219}
SHELL_SPECIAL={235:'blue',236:'blue',237:'orange',238:'purple'}
SRC=lambda m: Path(os.environ['WINDIR'])/'SystemResources'/(m+'.dll.mun')
def recolor(arr, rgb,mode):
 a=arr.astype(np.float32)/255
 r,g,b=a[...,0],a[...,1],a[...,2];hi=np.max(a[...,:3],axis=-1);lo=np.min(a[...,:3],axis=-1);delta=hi-lo
 hue=np.zeros_like(hi);mask=delta>0.001
 np.divide(g-b,delta,out=hue,where=mask&(hi==r))
 x=np.divide(b-r,delta,out=np.zeros_like(hi),where=mask&(hi==g));hue=np.where(mask&(hi==g),x+2,hue)
 x=np.divide(r-g,delta,out=np.zeros_like(hi),where=mask&(hi==b));hue=np.where(mask&(hi==b),x+4,hue);hue=(hue/6)%1.
 sat=delta/np.maximum(.001,hi)
 centers={'blue':(.57,.15),'yellow':(.13,.13),'orange':(.065,.085),'purple':(.77,.13)}
 if mode=='folder':
  # Stock Windows folder art is usually yellow; customized themes may be blue.
  valid=(a[...,3]>.2)&(sat>.16)&(hi>.15)
  scores={name:np.sum(valid&(np.minimum(abs(hue-cent),1-abs(hue-cent))<width)) for name,(cent,width) in centers.items() if name in ('blue','yellow')}
  mode=max(scores,key=scores.get)

 center,width=centers[mode]; dist=np.minimum(abs(hue-center),1-abs(hue-center))
 w=np.clip((width-dist)/.035,0,1)*np.clip((sat-.08)/.16,0,1)*(a[...,3]>0)
 active=w>.75
 if not active.any():return arr
 # preserve shading relative to source color; special glyph insets remain darker.
 lum=.2126*r+.7152*g+.0722*b
 mid=np.median(lum[active]);ref=np.array(rgb,dtype=np.float32)/255
 d=np.clip((lum-mid)/np.maximum(np.where(lum>=mid,1-mid,mid),.18),-1,1)[...,None]
 shade=np.where(d>=0,ref+(1-ref)*d*.92,ref+ref*d*.92)
 out=arr.copy();out[...,:3]=np.rint(np.clip(a[...,:3]*(1-w[...,None])+shade*w[...,None],0,1)*255).astype(np.uint8)
 return out
def mutate(entry, rgb,mode):
 val=entry[-1];w,h=entry[0] or 256,entry[1] or 256
 if val.startswith(b'\x89PNG'):
  im=Image.open(io.BytesIO(val)).convert('RGBA');orig=np.asarray(im);out=recolor(orig,rgb,mode)
  if np.array_equal(orig,out):return val
  buf=io.BytesIO();Image.fromarray(out).save(buf,format='PNG');return buf.getvalue()
 # Preserve BMP header, alpha, transparent mask and exact byte count for 32-bit frames.
 if len(val)>=40:
  hdr,ww,hh,planes,bpp,compression=struct.unpack_from('<IiiHHI',val)
  if hdr==40 and ww==w and hh==h*2 and bpp==32 and compression==0 and len(val)>=40+4*w*h:
   bgra=np.frombuffer(val,dtype=np.uint8,count=4*w*h,offset=40).reshape(h,w,4);rgba=bgra[:,:,[2,1,0,3]].copy();out=recolor(rgba,rgb,mode)
   return val[:40]+out[:,:,[2,1,0,3]].tobytes()+val[40+4*w*h:]
 return val
kernel=WinDLL('kernel32',use_last_error=True)
begin=kernel.BeginUpdateResourceW; begin.argtypes=[wintypes.LPCWSTR,wintypes.BOOL];begin.restype=wintypes.HANDLE
update=kernel.UpdateResourceW;update.argtypes=[wintypes.HANDLE,c_void_p,c_void_p,wintypes.WORD,c_void_p,wintypes.DWORD];update.restype=wintypes.BOOL
end=kernel.EndUpdateResourceW;end.argtypes=[wintypes.HANDLE,wintypes.BOOL];end.restype=wintypes.BOOL
def pe_write(path, res):
 # Standard PE32+ resource-only DLL; no executable code or entrypoint.
 tree={}
 for (typ,name,lang),data in res.items():tree.setdefault(typ,{}).setdefault(name,{})[lang]=data
 sec=bytearray(); entries=[]; datas=[]
 def alloc(n):
  off=len(sec);sec.extend(b'\0'*n);return off
 def write(off,fmt,*args):struct.pack_into(fmt,sec,off,*args)
 def order(d):return sorted(d,key=lambda k:(0,k.casefold()) if isinstance(k,str) else (1,k))
 def build(d):
  a=alloc(16+8*len(d));ks=order(d);nn=sum(isinstance(k,str) for k in ks);write(a+12,'<HH',nn,len(d)-nn)
  for i,k in enumerate(ks):
   o=a+16+8*i
   if isinstance(k,str):
    raw=k.encode('utf-16-le');b=alloc(2+len(raw));write(b,'<H',len(raw)//2);sec[b+2:b+2+len(raw)]=raw;kid=0x80000000|b
   else:kid=k
   if isinstance(d[k],dict):off=0x80000000|build(d[k])
   else:off=alloc(16);datas.append((off,d[k]))
   write(o,'<II',kid,off)
  return a
 build(tree)
 rva=4096
 for o,data in datas:
  sec.extend(b'\0'*((-len(sec))%4));pos=alloc(len(data));sec[pos:pos+len(data)]=data;write(o,'<IIII',rva+pos,len(data),0,0)
 image_size=(rva+len(sec)+4095)&~4095;raw_size=(len(sec)+511)&~511
 header=bytearray(512);header[:2]=b'MZ';struct.pack_into('<I',header,60,128);header[128:132]=b'PE\0\0'
 struct.pack_into('<HHIIIHH',header,132,0x8664,1,0,0,0,240,0x2022)
 o=152;struct.pack_into('<HBBIIIIIQIIHHHHHHIIIIHHQQQQII',header,o,0x20b,14,0,0,raw_size,0,0,0,0x180000000,4096,512,6,0,0,0,6,0,0,image_size,512,0,2,0x100,0x100000,0x1000,0x100000,0x1000,0,16)
 struct.pack_into('<II',header,o+112+16,rva,len(sec))
 struct.pack_into('<8sIIIIIIHHI',header,o+240,b'.rsrc\0\0\0',len(sec),rva,raw_size,512,0,0,0,0,0x40000040)
 path.write_bytes(header+sec+b'\0'*(raw_size-len(sec)))
def supplementary(theme,rgb):
 results=[]
 for name,src,typ,ids in [('windows-storage',Path(os.environ['WINDIR'])/'System32'/'windows.storage.dll','PNG',{2}),('ExplorerFrame',Path(os.environ['WINDIR'])/'SystemResources'/'ExplorerFrame.dll.mun','IMAGE',set(range(60013,60021))|set(range(60077,60085))|set(range(60185,60193))|set(range(60229,60237)))]:
  src_r=load_pe(src);modified={}
  for k,v in src_r.items():
   if k[0]!=typ or k[1] not in ids:continue
   im=Image.open(io.BytesIO(v)).convert('RGBA');data=recolor(np.asarray(im),rgb,'folder');f=io.BytesIO();Image.fromarray(data).save(f,format='PNG');modified[k]=f.getvalue()
  out=theme/(name+'.dll');tmp=theme/(name+'.new.dll');pe_write(tmp,modified);assert load_pe(tmp)==modified
  ll=kernel.LoadLibraryExW;ll.argtypes=[wintypes.LPCWSTR,wintypes.HANDLE,wintypes.DWORD];ll.restype=wintypes.HMODULE;handle=ll(str(tmp),None,0x22)
  if not handle:raise ctypes.WinError(ctypes.get_last_error())
  kernel.FreeLibrary.argtypes=[wintypes.HMODULE];kernel.FreeLibrary(handle);os.replace(tmp,out);results.append((0,len(modified),out))
 return results
def mode_for(m,k):
 if m=='imageres':return 'folder' if k in BLUE or k in YELLOW else None
 if m=='explorer':return 'folder' if k in {'ICO_MYCOMPUTER',101,252} else None
 return SHELL_SPECIAL.get(k,'folder' if k in SHELL_YELLOW else None)
def resource(theme,m,palette):
 src=(Path(os.environ['WINDIR'])/'explorer.exe' if m=='explorer' else SRC(m));r=load_pe(src);colored={};groups={};owners={}
 for k,v in r.items():
  if k[0]!=14:continue
  mode=mode_for(m,k[1])
  for e in ico_group(r,k,v):owners.setdefault((3,e[7],k[2]),set()).add(mode)
 for k,v in r.items():
  if k[0]!=14:continue
  mode=mode_for(m,k[1])
  if not mode:continue
  new=bytearray(v)
  for i,e in enumerate(ico_group(r,k,v)):
   rid=(3,e[7],k[2]);old=e[-1]
   if owners[rid]!={mode}:continue
   data=mutate(e,palette,mode)
   if data!=old:colored[rid]=data;struct.pack_into('<I',new,6+14*i+8,len(data))
  if any((3,e[7],k[2]) in colored for e in ico_group(r,k,v)):groups[k]=bytes(new)
 out=theme/(m+'.dll');tmp=theme/(m+'.new.dll')
 if tmp.exists():tmp.unlink()
 selected={k:v for k,v in r.items() if k[0] in (3,14)}
 selected.update(colored);selected.update(groups);pe_write(tmp,selected)
 chk=load_pe(tmp);assert chk==selected
 # Validate the data-only module can be loaded by the Windows resource loader.
 ll=kernel.LoadLibraryExW;ll.argtypes=[wintypes.LPCWSTR,wintypes.HANDLE,wintypes.DWORD];ll.restype=wintypes.HMODULE
 handle=ll(str(tmp),None,0x22)
 if not handle:raise ctypes.WinError(ctypes.get_last_error())
 kernel.FreeLibrary.argtypes=[wintypes.HMODULE];kernel.FreeLibrary(handle)
 os.replace(tmp,out)
 return len(groups),len(colored),out
def generate(hexval, output_root=None):
 hexval=hexval.strip().lstrip('#').upper();assert len(hexval)==6
 palette=tuple(bytes.fromhex(hexval));out=(root if output_root is None else Path(output_root))/'Themes'/hexval;out.mkdir(parents=True,exist_ok=True)
 names=['imageres','shell32','explorer','windows-storage','ExplorerFrame']
 marker=out/'verified.json'
 if marker.exists() and (out/'theme.ini').exists() and all((out/(n+'.dll')).exists() for n in names):
  data=json.loads(marker.read_text(encoding='utf8'))
  if len(data)==5 and all(len(load_pe(out/(n+'.dll')))>0 for n in names):
   return out,[(x[0],x[1],out/(names[i]+'.dll')) for i,x in enumerate(data)]
 results=[resource(out,m,palette) for m in ['imageres','shell32','explorer']]+supplementary(out,palette)
 (out/'theme.ini').write_text('[redirections]\n%SystemRoot%\\System32\\imageres.dll=imageres.dll\n%SystemRoot%\\System32\\shell32.dll=shell32.dll\n%SystemRoot%\\explorer.exe=explorer.dll\n%SystemRoot%\\System32\\windows.storage.dll=windows-storage.dll\n%SystemRoot%\\System32\\ExplorerFrame.dll=ExplorerFrame.dll\n',encoding='ascii')
 (out/'verified.json').write_text(json.dumps([list(x[:2]) for x in results]),encoding='utf8')
 return out,results
def previews(theme):
 out=Image.new('RGB',(840,220),'#242830');pen=ImageDraw.Draw(out)
 for ix,m in enumerate(['imageres','shell32']):
  p=load_pe(SRC(m));q=load_pe(theme/(m+'.dll'));ids=(3,112,113,184,108,189) if m=='imageres' else (4,5,20,39,46,267)
  for j,n in enumerate(ids):
   k=next(k for k in p if k[0]==14 and k[1]==n)
   for row,r in enumerate([p,q]):
    im=as_image(max(ico_group(r,k,r[k]),key=lambda x:(x[0] or 256)*(x[1] or 256)));im.thumbnail((64,64),Image.Resampling.LANCZOS);x=(ix*6+j)*70;y=15+row*100;out.paste(im,(x+(70-im.width)//2,y),im);pen.text((x+13,y+66),str(n),fill='white')
 out.save(root/'preview.png')
if __name__=='__main__' and len(sys.argv)>1:
 theme,results=generate(sys.argv[1]);print(theme,[(x[0],x[1]) for x in results],flush=True)
