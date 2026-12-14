# Sube las texturas «Retro» (64 px, pixel art) a 512 px con bordes limpios (Scale2x ×3) y crea su normal map.
import numpy as np, os, sys
from PIL import Image, ImageFilter
src, dst = sys.argv[1], sys.argv[2]
os.makedirs(dst, exist_ok=True)
def scale2x(a):
    H,W=a.shape[:2]; P=np.pad(a,((1,1),(1,1),(0,0)),mode='wrap')
    B=P[0:H,1:W+1]; D=P[1:H+1,0:W]; E=P[1:H+1,1:W+1]; F=P[1:H+1,2:W+2]; Hh=P[2:H+2,1:W+1]
    eq=lambda x,y: np.all(x==y,axis=-1)
    c=(~eq(B,Hh))&(~eq(D,F))
    E0=np.where((c&eq(D,B))[...,None],D,E); E1=np.where((c&eq(B,F))[...,None],F,E)
    E2=np.where((c&eq(D,Hh))[...,None],D,E); E3=np.where((c&eq(Hh,F))[...,None],F,E)
    o=np.zeros((H*2,W*2,a.shape[2]),a.dtype); o[0::2,0::2]=E0; o[0::2,1::2]=E1; o[1::2,0::2]=E2; o[1::2,1::2]=E3
    return o
rng=np.random.default_rng(3)
def grano(n):
    r=rng.normal(size=(n,n)); f=np.fft.fftfreq(n); FX,FY=np.meshgrid(f,f)
    x=np.real(np.fft.ifft2(np.fft.fft2(r)*np.exp(-((FX*n/90)**2+(FY*n/90)**2)))); return (x-x.mean())/x.std()
hechas=0
for f in sorted(os.listdir(src)):
    if not f.endswith('.png') or f.endswith('_depth.png') or f.startswith('window') or f.startswith('door'): continue
    im=Image.open(os.path.join(src,f)).convert('RGBA'); a=np.array(im)
    if a.shape[0]>128: continue
    for _ in range(3): a=scale2x(a)
    hd=Image.fromarray(a).filter(ImageFilter.GaussianBlur(0.9)).resize((512,512),Image.LANCZOS)
    rgb=np.array(hd).astype(float)/255; n=rgb.shape[0]
    g=grano(n); rgb[...,:3]*= (1+0.05*g)[...,None]
    veta=None
    if 'wood' in f or 'timber' in f or 'planks' in f:
        r=rng.normal(size=(n,n)); fq=np.fft.fftfreq(n); FX,FY=np.meshgrid(fq,fq)
        veta=np.real(np.fft.ifft2(np.fft.fft2(r)*np.exp(-((FX*n/600)**2+(FY*n/25)**2)))); veta=(veta-veta.mean())/veta.std()
        if 'horizontal' in f: veta=veta.T
        rgb[...,:3]*=(1+0.07*veta)[...,None]
    Image.fromarray((np.clip(rgb,0,1)*255).astype(np.uint8)).save(os.path.join(dst,f))
    # altura: el mapa de profundidad si existe; si no, el brillo
    d=os.path.join(src,f[:-4]+'_depth.png')
    if os.path.exists(d):
        h=np.array(Image.open(d).convert('L').resize((n,n),Image.BICUBIC)).astype(float)/255*2.5
    else:
        h=np.array(hd.convert('L')).astype(float)/255*1.6
    h=h+0.12*g+(0.25*veta if veta is not None else 0)
    h=np.array(Image.fromarray((np.clip(h/3,0,1)*255).astype(np.uint8)).filter(ImageFilter.GaussianBlur(1.2))).astype(float)/255*3
    gy,gx=np.gradient(h); k=6.0
    nr=np.stack([-gx*k,gy*k,np.ones_like(h)],-1); nr/=np.linalg.norm(nr,axis=-1,keepdims=True)
    Image.fromarray(((nr*0.5+0.5)*255).astype(np.uint8)).save(os.path.join(dst,f[:-4]+'_n.png'))
    hechas+=1
print('texturas', hechas)
