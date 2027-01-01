// Stateful GPU simulation. Original CA particle equations, original texture/composite passes.
texture Previous0,Previous1,Previous2,Previous3;
texture Initial0,Initial1,Initial2,Control,Data0,Data1,Data2,Data3,InitialAux;
texture Owners,Orbit0,Orbit1;
sampler S0:register(s0)=sampler_state{Texture=<Previous0>;MinFilter=Point;MagFilter=Point;MipFilter=Point;AddressU=Clamp;AddressV=Clamp;};
sampler S1:register(s1)=sampler_state{Texture=<Previous1>;MinFilter=Point;MagFilter=Point;MipFilter=Point;AddressU=Clamp;AddressV=Clamp;};
sampler S2:register(s2)=sampler_state{Texture=<Previous2>;MinFilter=Point;MagFilter=Point;MipFilter=Point;AddressU=Clamp;AddressV=Clamp;};
sampler S3:register(s3)=sampler_state{Texture=<Previous3>;MinFilter=Point;MagFilter=Point;MipFilter=Point;AddressU=Clamp;AddressV=Clamp;};
sampler S4:register(s4)=sampler_state{Texture=<Initial0>;MinFilter=Point;MagFilter=Point;MipFilter=Point;AddressU=Clamp;AddressV=Clamp;};
sampler S5:register(s5)=sampler_state{Texture=<Initial1>;MinFilter=Point;MagFilter=Point;MipFilter=Point;AddressU=Clamp;AddressV=Clamp;};
sampler S6:register(s6)=sampler_state{Texture=<Initial2>;MinFilter=Point;MagFilter=Point;MipFilter=Point;AddressU=Clamp;AddressV=Clamp;};
sampler S7:register(s7)=sampler_state{Texture=<Control>;MinFilter=Point;MagFilter=Point;MipFilter=Point;AddressU=Clamp;AddressV=Clamp;};
sampler S8:register(s8)=sampler_state{Texture=<Data0>;MinFilter=Point;MagFilter=Point;MipFilter=Point;AddressU=Clamp;AddressV=Clamp;};
sampler S9:register(s9)=sampler_state{Texture=<Data1>;MinFilter=Point;MagFilter=Point;MipFilter=Point;AddressU=Clamp;AddressV=Clamp;};
sampler S10:register(s10)=sampler_state{Texture=<Data2>;MinFilter=Point;MagFilter=Point;MipFilter=Point;AddressU=Clamp;AddressV=Clamp;};
sampler S11:register(s11)=sampler_state{Texture=<Data3>;MinFilter=Point;MagFilter=Point;MipFilter=Point;AddressU=Clamp;AddressV=Clamp;};
sampler S12:register(s12)=sampler_state{Texture=<InitialAux>;MinFilter=Point;MagFilter=Point;MipFilter=Point;AddressU=Clamp;AddressV=Clamp;};
sampler S13:register(s13)=sampler_state{Texture=<Owners>;MinFilter=Point;MagFilter=Point;MipFilter=Point;AddressU=Clamp;AddressV=Clamp;};
sampler S14:register(s14)=sampler_state{Texture=<Orbit0>;MinFilter=Point;MagFilter=Point;MipFilter=Point;AddressU=Clamp;AddressV=Clamp;};
sampler S15:register(s15)=sampler_state{Texture=<Orbit1>;MinFilter=Point;MagFilter=Point;MipFilter=Point;AddressU=Clamp;AddressV=Clamp;};
float LifeStep,MotionRate,Rate,BloodDuration,DoStep;
float2 ScreenPosition,ScreenSize;
float4x4 CullTransform;
struct Quad {float3 Position:POSITION0;float2 UV:TEXCOORD0;};
struct Pixel {float4 Position:POSITION0;float2 UV:TEXCOORD0;};
Pixel Fullscreen(Quad q){Pixel p;p.Position=float4(q.Position.xy*float2(2,-2),0,1);p.UV=q.UV;return p;}
struct State {float4 pv:COLOR0;float4 sr:COLOR1;float4 color:COLOR2;float4 aux:COLOR3;};
State Load(float2 uv)
{
 State p;p.pv=tex2D(S0,uv);p.sr=tex2D(S1,uv);p.color=tex2D(S2,uv);p.aux=tex2D(S3,uv);
 float4 control=tex2D(S7,uv);
 if(p.aux.x!=control.x){p.pv=tex2D(S4,uv);p.sr=tex2D(S5,uv);p.sr.w=control.w;p.color=tex2D(S6,uv);p.aux=float4(control.x,tex2D(S12,uv).xyz);}
 return p;
}
State Dead(State p){p.sr.w=0;p.color=0;return p;}
bool Culled(float2 pos){float2 v=mul(float4(pos-ScreenPosition,0,1),CullTransform).xy;return v.x<=-500 || v.y<=-500 || v.x>=ScreenSize.x+500 || v.y>=ScreenSize.y+500;}
float4 Owner(float id){return tex2D(S13,float2((clamp(id,0,254)+.5)/256,.5));}
float rem(State p,float duration){return saturate(p.sr.w/max(1,duration));}
float smooth(float x){x=saturate(x);return x*x*(3-2*x);}
float4 quant(float4 c){return floor(saturate(c)*255+.0001)/255;}
State Finish(State p){p.color=quant(p.color);return p;}
float4 Palette(float progress)
{
 float t=clamp((1-progress*progress*progress)*5-.5,0,4);
 float4 a,b;
 if(t<1){a=float4(255,255,182,255);b=float4(255,242,106,255);}
 else if(t<2){a=float4(255,242,106,255);b=float4(255,171,93,255);t-=1;}
 else if(t<3){a=float4(255,171,93,255);b=float4(220,220,220,255);t-=2;}
 else{a=float4(220,220,220,255);b=float4(55,55,55,255);t-=3;}
 return floor(lerp(a,b,t))/255;
}
float4 AdditivePalette(float r)
{
 // Match CPU float branch boundaries despite hardware reciprocal approximation.
 if(abs(r-.93)<.0000005)r=.93;
 if(abs(r-.80)<.0000005)r=.80;
 if(abs(r-.60)<.0000005)r=.60;
 if(abs(r-.35)<.0000005)r=.35;
 float t;float3 a,b;
 if(r>.93){t=(r-.93)/.07;a=float3(255,255,182);b=float3(255,242,106);}
 else if(r>.8){t=(r-.8)/.13;a=float3(255,242,106);b=float3(255,171,93);}
 else if(r>.6){t=(r-.6)/.2;a=float3(220,220,220);b=75;}
 else if(r>.35){t=(r-.35)/.25;a=float3(220,220,220);b=55;}
 else return float4(55,55,55,255)/255;
 t=1-pow(max(0,1-t),85);return float4(floor(lerp(a,b,t)),255)/255;
}
State SimFire(Pixel input)
{
 float2 uv=input.UV;State p=Load(uv);if(DoStep<.5)return p;if(p.sr.w<=0 || Culled(p.pv.xy))return Dead(p);
 float duration=tex2D(S5,uv).w,r=rem(p,duration);
 p.pv.xy+=p.pv.zw*MotionRate;p.pv.zw*=pow(.94,MotionRate);
 p.color=Palette(r);p.color.a=r*r;p.sr.w-=LifeStep;return Finish(p);
}
State SimAdditiveFire(Pixel input)
{
 float2 uv=input.UV;State p=Load(uv);if(DoStep<.5)return p;if(p.sr.w<=0 || Culled(p.pv.xy))return Dead(p);
 float r=rem(p,tex2D(S5,uv).w);p.pv.xy+=p.pv.zw*MotionRate;p.pv.zw*=pow(.94,MotionRate);
 p.color=AdditivePalette(r);p.color.a=r*r;p.sr.w-=LifeStep;return Finish(p);
}
State SimBlood(Pixel input)
{
 float2 uv=input.UV;State p=Load(uv);if(DoStep<.5)return p;if(p.sr.w<=0 || Culled(p.pv.xy))return Dead(p);
 p.pv.xy+=p.pv.zw;p.pv.zw*=.94;float r=p.sr.w/max(1,BloodDuration),speed=length(p.pv.zw);
 p.sr.xy=tex2D(S5,uv).xy*float2(1+speed*.25,1)*r;
 if(speed>.001)p.sr.z=atan2(p.pv.w,p.pv.z);p.color=tex2D(S6,uv)*r;p.sr.w-=1;return Finish(p);
}
State SimCosmic(Pixel input)
{
 float2 uv=input.UV;State p=Load(uv);if(DoStep<.5)return p;if(p.sr.w<=0 || Culled(p.pv.xy))return Dead(p);
 p.pv.xy+=p.pv.zw;p.pv.zw*=.94;float r=rem(p,tex2D(S5,uv).w),speed=length(p.pv.zw);
 p.sr.xy=tex2D(S5,uv).xy*float2(1+speed*.25,1)*r;
 if(speed>.001)p.sr.z=atan2(p.pv.w,p.pv.z);p.color=tex2D(S6,uv)*r;p.sr.w-=1;return Finish(p);
}
State SimLumen(Pixel input)
{
 float2 uv=input.UV;State p=Load(uv);if(DoStep<.5)return p;
 if(p.sr.w<=0)return Dead(p);float4 d=tex2D(S8,uv);
 if(tex2D(S7,uv).z>1 && d.y==1){float r=rem(p,tex2D(S5,uv).w);p.pv.xy=lerp(p.pv.xy,Owner(d.x).xy,.16);p.color=tex2D(S6,uv)*r;p.sr.xy=tex2D(S5,uv).xy*r;p.sr.w--;return Finish(p);}
 return SimCosmic(input);
}
State SimFlameWard(Pixel input)
{
 float2 uv=input.UV;State p=Load(uv);if(DoStep<.5)return p;if(p.sr.w<=0 || Culled(p.pv.xy))return Dead(p);
 float4 d=tex2D(S8,uv);float duration=tex2D(S5,uv).w;float progress=saturate((duration-p.sr.w+1)/duration),m=1-progress;
 float turn=12.566370614*(1-m*m*m);p.aux.y-=2;
 float radius=d.w*exp(.18*turn),angle=d.z+turn*.6*tex2D(S9,uv).x;
 float2 next=float2(d.x+cos(angle)*radius,p.aux.y+sin(angle)*radius);p.pv.zw=next-p.pv.xy;p.pv.xy=next;
 float speed=length(p.pv.zw);if(speed>.001)p.sr.z=atan2(p.pv.w,p.pv.z);
 float r=rem(p,duration),fade=saturate((1-r)/.1)*r,shrink=.5+.5*r;
 p.sr.xy=tex2D(S5,uv).xy*float2(1+speed*.25,1)*shrink;
 p.color=tex2D(S6,uv);p.color.a*=fade;p.sr.w--;return Finish(p);
}
State SimTrail(Pixel input)
{
 float2 uv=input.UV;State p=Load(uv);if(DoStep<.5)return p;if(p.sr.w<=0 || Culled(p.pv.xy))return Dead(p);
 float4 d=tex2D(S8,uv),e=tex2D(S9,uv);float duration=tex2D(S5,uv).w;
 p.pv.xy+=p.pv.zw;p.pv.zw*=d.w;float r=rem(p,duration),speed=length(p.pv.zw);
 float stretch=min(1+speed*e.x,e.y);p.sr.xy=tex2D(S5,uv).xy*pow(max(0,r),d.x)*float2(stretch,1);
 if(speed>.0001)p.sr.z=atan2(p.pv.w,p.pv.z);float fade=saturate((p.sr.w-1)/max(1,duration-1));
 p.color=d.y*(d.z==0?1:pow(max(0,fade),d.z));p.sr.w--;return Finish(p);
}
State SimBloodOrb(Pixel input)
{
 float2 uv=input.UV;State p=Load(uv);if(DoStep<.5)return p;if(p.sr.w<=0 || Culled(p.pv.xy))return Dead(p);
 p.pv.xy+=p.pv.zw;p.pv.zw*=.96;float r=rem(p,tex2D(S5,uv).w);
 p.sr.xy=tex2D(S5,uv).xy*float2(1+length(p.pv.zw)*.25,1)*smooth(r);
 if(dot(p.pv.zw,p.pv.zw)>.0001)p.sr.z=atan2(p.pv.w,p.pv.z);p.color=1;p.sr.w-=LifeStep;return Finish(p);
}
State SimUnlimited(Pixel input)
{
 float2 uv=input.UV;State p=Load(uv);if(DoStep<.5)return p;if(p.sr.w<=0 || Culled(p.pv.xy))return Dead(p);
 float4 d=tex2D(S8,uv);float duration=tex2D(S5,uv).w;p.pv.xy+=p.pv.zw;
 if(tex2D(S7,uv).z==2){p.pv.zw*=d.x;p.sr.xy=tex2D(S5,uv).xy*pow(max(.000001,d.y),duration-p.sr.w+1);}
 else{p.pv.zw*=float2(.93*.97,.93*.99);p.sr.xy=tex2D(S5,uv).xy*smooth(rem(p,duration));if(dot(p.pv.zw,p.pv.zw)>.0001)p.sr.z=atan2(p.pv.w,p.pv.z);}
 p.color=1;p.sr.w-=LifeStep;return Finish(p);
}
State SimLeaf(Pixel input)
{
 float2 uv=input.UV;State p=Load(uv);if(DoStep<.5)return p;if(p.sr.w<=0)return Dead(p);
 float4 d=tex2D(S8,uv),e=tex2D(S9,uv),f=tex2D(S10,uv);float4 owner=Owner(d.x);
 if(d.x<0 || d.x>=255)return Dead(p);
 if(owner.z<.5)return Dead(p);float duration=tex2D(S5,uv).w,r=rem(p,duration);
 p.pv.xy+=(owner.xy-p.aux.yz)*r;p.aux.yz=owner.xy;if(Culled(p.pv.xy))return Dead(p);
 float2 delta=owner.xy-p.pv.xy;if(dot(delta,delta)<=4)return Dead(p);
 p.pv.zw=lerp(p.pv.zw,normalize(delta)*d.y,d.z)*d.w;p.pv.xy+=p.pv.zw;
 p.sr.xy=tex2D(S5,uv).xy*float2(1+length(p.pv.zw)*e.x,1)*smooth(pow(max(0,r),e.y));
 if(dot(p.pv.zw,p.pv.zw)>.0001)p.sr.z=atan2(p.pv.w,p.pv.z);
 p.color=lerp(e.w,e.z,f.x<=0?1:saturate((duration-p.sr.w)/f.x));p.sr.w-=LifeStep;return Finish(p);
}
State SimBrimstone(Pixel input)
{
 float2 uv=input.UV;State p=Load(uv);if(DoStep<.5)return p;if(p.sr.w<=0 || Culled(p.pv.xy))return Dead(p);
 float4 a=tex2D(S8,uv),b=tex2D(S9,uv),c=tex2D(S10,uv),d=tex2D(S11,uv);
 float duration=tex2D(S5,uv).w,len=tex2D(S7,uv).z;
 if(len==11){float elapsed=duration-p.sr.w;if(elapsed<c.z){p.color=0;p.sr.w-=LifeStep;return p;}
  float lifetime=duration-c.z,ticks=elapsed-c.z+1,expansion=pow(saturate(ticks/c.x),c.y);
  float2 next=b.xy+b.zw*expansion;p.pv.zw=next-p.pv.xy;p.pv.xy=next;
  float age=saturate((ticks-1)/lifetime);p.sr.xy=tex2D(S5,uv).xy*lerp(a.y,1,pow(max(0,1-age),a.x));
  p.color=quant(quant(quant(min(1,ticks/lifetime/a.z))*(1-age))*a.w);
 }else if(len==4){float age=saturate((duration-p.sr.w)/duration);p.sr.xy=tex2D(S5,uv).xy*lerp(a.y,1,pow(max(0,1-age),a.x));p.color=quant(quant(quant(min(1,(age+1/duration)/a.z))*(1-age))*a.w);
 }else if(len==0){p.pv.xy+=p.pv.zw;p.pv.zw*=.94;float r=rem(p,duration);p.sr.xy=tex2D(S5,uv).xy*r;p.color=r;if(dot(p.pv.zw,p.pv.zw)>.0001)p.sr.z=atan2(p.pv.w,p.pv.z);
 }else{float progress=saturate((duration-p.sr.w+1)/duration);float turn=6.283185307*b.y*(1-pow(max(0,1-progress),b.z));p.aux.y-=c.x;
  float radius=a.w*exp(clamp(b.w*turn,-10,10)),angle=a.z+turn*b.x*d.x;
  float2 next=float2(a.x+cos(angle)*radius,p.aux.y+sin(angle)*radius);p.pv.zw=next-p.pv.xy;p.pv.xy=next;p.sr.z=atan2(p.pv.w,p.pv.z);
  p.sr.xy=tex2D(S5,uv).xy*float2(1+length(p.pv.zw)*c.y,1)*lerp(1,c.z,progress);p.color=quant(quant(min(1,progress/c.w))*rem(p,duration));
 }
 p.sr.w-=LifeStep;return Finish(p);
}
State SimSpiral(Pixel input)
{
 float2 uv=input.UV;State p=Load(uv);if(DoStep<.5)return p;if(p.sr.w<=0)return Dead(p);
 float4 a=tex2D(S8,uv),b=tex2D(S9,uv);float4 owner=Owner(b.y);if(owner.z<.5)return Dead(p);
 float2 ownerUV=float2((clamp(b.y,0,254)+.5)/256,.5);float4 settings0=tex2D(S14,ownerUV),settings1=tex2D(S15,ownerUV);
 float duration=tex2D(S5,uv).w,progress=saturate((duration-p.sr.w+1)/duration);
 float turn=6.283185307*settings0.x*(1-pow(max(0,1-progress),max(.01,settings0.y)));p.aux.y-=settings0.z;
 float radius=a.w*exp(clamp(settings0.w*turn,-20,20)),angle=a.z+turn*settings1.x*b.x;
 float2 next=float2(a.x+cos(angle)*radius,p.aux.y+sin(angle)*radius);
 p.pv.zw=next-(p.pv.xy-p.aux.zw);p.pv.xy=next+owner.xy;p.aux.zw=owner.xy;if(Culled(p.pv.xy))return Dead(p);
 float speed=length(p.pv.zw);if(speed>.001)p.sr.z=atan2(p.pv.w,p.pv.z);float r=rem(p,duration),shrink=lerp(settings1.z,1,r);
 p.sr.xy=tex2D(S5,uv).xy*float2(1+speed*settings1.w,1)*shrink;p.color=saturate((1-r)/max(.001,settings1.y))*r;
 p.sr.w-=LifeStep;return Finish(p);
}
State SimWarbanner(Pixel input)
{
 float2 uv=input.UV;State p=Load(uv);if(DoStep<.5)return p;if(p.sr.w<=0)return Dead(p);
 float4 a=tex2D(S8,uv);float duration=tex2D(S5,uv).w;p.pv.xy+=p.pv.zw;p.aux.w+=Rate;
 float progress=saturate(p.aux.w/duration);if(progress<.5)p.sr.xy*=.95;
 p.color=tex2D(S6,uv)*(1-progress*progress*progress);
 if(progress<.8){p.pv.zw*=.95;p.aux.yz*=.95;}p.pv.zw=lerp(p.pv.zw,p.aux.yz,a.w);
 p.sr.z=atan2(p.pv.w,p.pv.z)+1.570796327;p.sr.xy*=float2(1-.2*a.z,1+.2*a.z);
 p.sr.w=max(0,ceil(duration-p.aux.w));return Finish(p);
}
technique Fire {pass FirePass {VertexShader=compile vs_3_0 Fullscreen();PixelShader=compile ps_3_0 SimFire();}}
technique AdditiveFire {pass AdditiveFirePass {VertexShader=compile vs_3_0 Fullscreen();PixelShader=compile ps_3_0 SimAdditiveFire();}}
technique Blood {pass BloodPass {VertexShader=compile vs_3_0 Fullscreen();PixelShader=compile ps_3_0 SimBlood();}}
technique Cosmic {pass CosmicPass {VertexShader=compile vs_3_0 Fullscreen();PixelShader=compile ps_3_0 SimCosmic();}}
technique Lumen {pass LumenPass {VertexShader=compile vs_3_0 Fullscreen();PixelShader=compile ps_3_0 SimLumen();}}
technique FlameWard {pass FlameWardPass {VertexShader=compile vs_3_0 Fullscreen();PixelShader=compile ps_3_0 SimFlameWard();}}
technique Trail {pass TrailPass {VertexShader=compile vs_3_0 Fullscreen();PixelShader=compile ps_3_0 SimTrail();}}
technique BloodOrb {pass BloodOrbPass {VertexShader=compile vs_3_0 Fullscreen();PixelShader=compile ps_3_0 SimBloodOrb();}}
technique Unlimited {pass UnlimitedPass {VertexShader=compile vs_3_0 Fullscreen();PixelShader=compile ps_3_0 SimUnlimited();}}
technique Leaf {pass LeafPass {VertexShader=compile vs_3_0 Fullscreen();PixelShader=compile ps_3_0 SimLeaf();}}
technique Brimstone {pass BrimstonePass {VertexShader=compile vs_3_0 Fullscreen();PixelShader=compile ps_3_0 SimBrimstone();}}
technique Spiral {pass SpiralPass {VertexShader=compile vs_3_0 Fullscreen();PixelShader=compile ps_3_0 SimSpiral();}}
technique Warbanner {pass WarbannerPass {VertexShader=compile vs_3_0 Fullscreen();PixelShader=compile ps_3_0 SimWarbanner();}}

