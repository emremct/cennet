// Zentangle pattern library. Every function takes a point in pattern space (one cell is about 1 unit)
// and returns ink coverage 0..1, antialiased with screen derivatives.
#ifndef CENNET_PATTERNS
#define CENNET_PATTERNS

float  h11(float n){ return frac(sin(n*127.1)*43758.5453); }
float  h21(float2 p){ p=frac(p*float2(123.34,456.21)); p+=dot(p,p+45.32); return frac(p.x*p.y); }
float2 h22(float2 p){ float n=h21(p); return float2(n,h21(p+n+17.3)); }
float  vnoise(float2 p){ float2 i=floor(p),f=frac(p); f=f*f*(3-2*f);
  return lerp(lerp(h21(i),h21(i+float2(1,0)),f.x),lerp(h21(i+float2(0,1)),h21(i+1),f.x),f.y); }
float  fbm(float2 p){ float a=.5,s=0; for(int i=0;i<5;i++){ s+=a*vnoise(p); p=mul(float2x2(1.6,1.2,-1.2,1.6),p)+3.7; a*=.5; } return s; }

// d: signed distance (negative inside ink), px: pixel footprint in the same space
float aa(float d,float px){ return saturate(.5-d/max(px,1e-5)); }
float lineAt(float x,float w,float px){ float fade=saturate(1.6-px*2.2); return aa(abs(frac(x+.5)-.5)-w,px)*fade+(1-fade)*w*2; }

float2 rot2(float2 p,float a){ float s=sin(a),c=cos(a); return float2(c*p.x-s*p.y,s*p.x+c*p.y); }
float sdVesica(float2 p,float r,float d){ p=abs(p); float b=sqrt(r*r-d*d); return ((p.y-b)*d>p.x*b)?length(p-float2(0,b)):length(p-float2(-d,0))-r; }

float patStripes(float2 p,float px){ return lineAt(p.x*2+sin(p.y*1.7)*.25,.2,px*2); }
float patScales(float2 p,float px){
  float k=0; p.y*=1.6; px*=1.3;
  for(int j=1;j>=-1;j--){ float r=floor(p.y)+j; float ox=fmod(abs(r),2)*.5; float cx=floor(p.x+ox)+.5-ox;
    for(int i=-1;i<=1;i++){ float d=length(float2(p.x-cx-i,(p.y-r)*.8)); if(d<.62){ float a=aa(abs(d-.58)-.045,px); a=max(a,aa(abs(d-.38)-.035,px)); a=max(a,aa(d-.13,px)); k=a; } } }
  return k; }
float patSpiral(float2 p,float px){ float2 c=floor(p)+.5; float2 q=p-c; float s=h21(c)>.5?1:-1; float r=length(q),a=atan2(q.y,q.x)/6.2832*s;
  float k=lineAt(r*5-a,.23,px*5); k*=aa(r-.46,px); return max(k,aa(abs(r-.47)-.025,px)); }
float patDots(float2 p,float px){ p.x+=fmod(abs(floor(p.y*2)),2)*.25; float2 q=frac(p*2)-.5; float r=.16+.16*h21(floor(p*2)); return aa(length(q)-r,px*2); }
float patChecker(float2 p,float px){ p+=.18*sin(p.yx*2.1); float2 q=frac(p*1.5)-.5; float d=q.x*q.y; return aa(d*2.2,px*1.6); }
float patWaves(float2 p,float px){ return lineAt(p.y*2.6+sin(p.x*3.1)*.55+sin(p.x*1.3+p.y)*.3,.17,px*3.2); }
float patTruchet(float2 p,float px){ float2 c=floor(p*1.6),q=frac(p*1.6)-.5; if(h21(c)>.5) q.x=-q.x; float d=min(abs(length(q-.5)-.5),abs(length(q+.5)-.5)); return aa(d-.13,px*1.6); }
float patConc(float2 p,float px){ float2 g=p*.8; float2 c=floor(g)+.5; float2 q=g-c; float r=length(q); return max(lineAt(r*6,.2,px*5),0)*aa(r-.48,px)+aa(.03-abs(r-.5),px)*0; }
float patEyes(float2 p,float px){ p.x+=fmod(abs(floor(p.y*1.4)),2)*.5; float2 g=float2(p.x,p.y*1.4); float2 q=frac(g)-.5; float2 e=float2(q.x,q.y/1.4);
  float d=sdVesica(e.yx,.42,.26); float k=aa(abs(d)-.022,px); k=max(k,aa(abs(d-.07)-.014,px)); float r=length(e); k=max(k,aa(r-.085,px)); k=max(k,aa(abs(r-.13)-.014,px)); return k; }
float patHatch(float2 p,float px){ float k=lineAt((p.x+p.y)*3.2,.12,px*4.5); float m=step(.5,vnoise(p*.7)); return max(k,m*lineAt((p.x-p.y)*3.2,.1,px*4.5)); }
float patBrick(float2 p,float px){ float2 g=p*float2(1.2,2.4); g.x+=.5*fmod(abs(floor(g.y)),2); float2 q=abs(frac(g)-.5); float d=max(q.x-.40,(q.y-.36)); return aa(-d,px*2)*.0+aa(.0-d,px*2); }
float patFeather(float2 p,float px){ float2 q=float2(abs(frac(p.x)-.5),p.y); float k=lineAt(q.y*4-q.x*3.4,.15,px*5); return max(k,aa(q.x-.035,px)); }

float inkPattern(float id,float2 p){
  float px=max(length(ddx(p)),length(ddy(p)));
  if(id<1.5) return patStripes(p,px);
  if(id<2.5) return patScales(p,px);
  if(id<3.5) return patDots(p,px);
  if(id<4.5) return patChecker(p,px);
  if(id<5.5) return patSpiral(p,px);
  if(id<6.5) return patWaves(p,px);
  if(id<7.5) return patTruchet(p,px);
  if(id<8.5) return patEyes(p,px);
  if(id<9.5) return patHatch(p,px);
  if(id<10.5) return patConc(p,px);
  if(id<11.5) return patBrick(p,px);
  return patFeather(p,px);
}

// The leaf print: big overlapping leaves in magenta, orange, olive, teal, navy, on cream.
float3 leafColor(float h){
  if(h<.2) return float3(.62,.05,.30);
  if(h<.38) return float3(.90,.27,.06);
  if(h<.54) return float3(.25,.27,.05);
  if(h<.68) return float3(.05,.28,.30);
  if(h<.82) return float3(.05,.03,.12);
  return float3(.45,.20,.36);
}
float3 leafPrint(float2 p,float3 ground){
  float px=max(length(ddx(p)),length(ddy(p))); float3 c=ground;
  for(int L=0;L<2;L++){ float2 q=p*(L==0?1.0:1.25)+L*7.7; float2 i=floor(q);
    for(int y=-1;y<=1;y++) for(int x=-1;x<=1;x++){ float2 id=i+float2(x,y); float2 r=h22(id+L*31.7); float2 d=q-id-r*.7-.15;
      float a=(r.x-.5)*2.6+.5; d=rot2(d,a); d.x+=d.y*d.y*.5*(r.y-.5); float s=sdVesica(d,.95,.74+.08*r.y); float m=aa(s,px*1.4);
      float3 lc=leafColor(h21(id*1.7+L*3.1)); lc=lerp(lc,ground,aa(abs(d.x)-.012,px*1.4)*.8); c=lerp(c,lc,m); } }
  return c;
}
#endif
