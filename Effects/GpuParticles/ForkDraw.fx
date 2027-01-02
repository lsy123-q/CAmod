// Fork-style immutable seeds + elapsed time. No simulation pass, state RT or readback.
float4x4 Transform;
float2 Offset;
float4 Clock,Prefix,OwnerPosition,Orbit0,Orbit1,PreviousOrbit0,PreviousOrbit1;
float BloodDuration,RateClock,GlobalStep,RateStep;
float FireAlpha;
float4 FireHot,FireWarm,FireFlame,FireSmoke,FireDim,FireEnd;
texture RateHistory;
sampler History:register(s0)=sampler_state{Texture=<RateHistory>;MinFilter=Point;MagFilter=Point;MipFilter=Point;AddressU=Clamp;AddressV=Clamp;};
sampler Texture:register(s0);
struct Q{float3 Position:POSITION0;float2 UV:TEXCOORD0;};
struct Seed{float4 PV:NORMAL0;float4 SR:NORMAL1;float4 Birth:NORMAL2;float4 D0:NORMAL3;float4 D1:NORMAL4;float4 D2:NORMAL5;float4 D3:NORMAL6;float4 Aux:NORMAL7;float4 Integral:NORMAL8;float4 Color:COLOR0;float Depth:NORMAL9;};
struct Pixel{float4 Position:POSITION0;float2 UV:TEXCOORD0;float4 Color:TEXCOORD1;};
struct Value{float2 Pos,Velocity,Scale;float Rotation;float4 Color;};
float4 quant(float4 c){return floor(saturate(c)*255+.0001)/255;}
float smooth(float x){x=saturate(x);return x*x*(3-2*x);}
float decay(float d,float n){if(n<=0)return 1;float value=abs(d)==0?0:pow(abs(d),n);return d<0 && fmod(n,2)>.5?-value:value;}
float geometric(float d,float n){return n<=0?0:abs(1-d)<.000001?n:(1-decay(d,n))/(1-d);}
float2 orbitLimited(float4 a,float4 b,float4 c,float progress,float rise,float limit)
{
 float turn=6.283185307*b.x*(1-pow(max(0,1-progress),max(.01,b.y)));
 float radius=a.w*exp(clamp(b.w*turn,-limit,limit)),angle=a.z+turn*c.x*c.y;
 return float2(a.x+cos(angle)*radius,a.y-rise+sin(angle)*radius);
}
float2 orbit(float4 a,float4 b,float4 c,float progress,float rise){return orbitLimited(a,b,c,progress,rise,20);}
float rateAt(float step)
{
 float index=fmod(step,8192);return tex2Dlod(History,float4(float2(fmod(index,256)+.5,floor(index/256)+.5)/float2(256,32),0,0)).x;
}
float rateStepsBelow(Seed s,float fraction,float n)
{
 float threshold=s.Birth.z+s.SR.w*fraction-s.D1.x;
 if(RateClock<threshold)return n;
 float lo=s.Integral.w+1,hi=GlobalStep;
 for(int i=0;i<13;i++){float mid=floor((lo+hi)*.5);if(rateAt(mid)>=threshold)hi=mid;else lo=mid+1;}
 return clamp(lo-s.Integral.w-1,0,n);
}
float4 Palette(float progress)
{
 float t=clamp((1-progress*progress*progress)*5-.5,0,4);float4 a,b;
 if(t<1){a=FireHot;b=FireWarm;}
 else if(t<2){a=FireWarm;b=FireFlame;t-=1;}
 else if(t<3){a=FireFlame;b=FireSmoke;t-=2;}
 else{a=FireSmoke;b=FireEnd;t-=3;}
 return floor(lerp(a,b,t))/255;
}
float4 AdditivePalette(float r)
{
 if(abs(r-.93)<.0000005)r=.93;if(abs(r-.80)<.0000005)r=.80;
 if(abs(r-.60)<.0000005)r=.60;if(abs(r-.35)<.0000005)r=.35;
 float t;float4 a,b;
 if(r>.93){t=(r-.93)/.07;a=FireHot;b=FireWarm;}
 else if(r>.8){t=(r-.8)/.13;a=FireWarm;b=FireFlame;}
 else if(r>.6){t=(r-.6)/.2;a=FireSmoke;b=FireDim;}
 else if(r>.35){t=(r-.35)/.25;a=FireSmoke;b=FireEnd;}
 else{t=0;a=FireEnd;b=FireEnd;}
 t=1-pow(max(0,1-t),85);return floor(lerp(a,b,t))/255;
}
Value evaluate(Seed s,int kernel)
{
 Value o;o.Pos=s.PV.xy;o.Velocity=s.PV.zw;o.Scale=s.SR.xy;o.Rotation=s.SR.z;o.Color=s.Color;
 float n=max(0,Clock.x-s.Birth.x);if(n<.5)return o;
 float elapsed=max(0,Clock.y-s.Birth.y-Clock.z),remaining=s.Birth.w-elapsed;
 float r=saturate(remaining/max(1,s.SR.w)),duration=max(1,s.SR.w),speed;
 if(kernel!=12 && remaining<=0){o.Color=0;return o;}
 if(kernel==0 || kernel==1)
 {
  float inv=1/max(.00000000000000000001,s.Integral.x);
  o.Pos+=s.PV.zw*(Prefix.y-s.Integral.y)*inv;o.Velocity*=Prefix.x*inv;
  o.Color=kernel==0?Palette(r):AdditivePalette(r);o.Color.a*=r*r;
 }
 else if(kernel==2 || kernel==3 || kernel==4)
 {
  o.Pos+=s.PV.zw*geometric(.94,n);o.Velocity*=decay(.94,n);
  float fraction=kernel==2?saturate(remaining/max(1,BloodDuration)):r;
  o.Scale*=float2(1+length(o.Velocity)*.25,1)*fraction;
  if(length(o.Velocity)>.001)o.Rotation=atan2(o.Velocity.y,o.Velocity.x);
  o.Color=s.Color*fraction;
 }
 else if(kernel==5)
 {
  float progress=saturate(n/duration),previous=saturate((n-1)/duration);
  float4 b=float4(2,3,2,.18),c=float4(.6,s.D1.x,0,0);
  o.Pos=orbit(s.D0,b,c,progress,2*n);
  float2 last=n<1.5?s.PV.xy:orbit(s.D0,b,c,previous,2*(n-1));o.Velocity=o.Pos-last;
  speed=length(o.Velocity);if(speed>.001)o.Rotation=atan2(o.Velocity.y,o.Velocity.x);
  o.Scale*=float2(1+speed*.25,1)*(.5+.5*r);o.Color=s.Color;o.Color.a*=saturate((1-r)/.1)*r;
 }
 else if(kernel==6)
 {
  o.Pos+=s.PV.zw*geometric(s.D0.w,n);o.Velocity*=decay(s.D0.w,n);speed=length(o.Velocity);
  o.Scale*=pow(max(0,r),s.D0.x)*float2(min(1+speed*s.D1.x,s.D1.y),1);
  if(speed>.0001)o.Rotation=atan2(o.Velocity.y,o.Velocity.x);
  float fade=saturate((remaining-1)/max(1,duration-1));o.Color=s.D0.y*(s.D0.z==0?1:pow(max(0,fade),s.D0.z));
 }
 else if(kernel==7)
 {
  o.Pos+=s.PV.zw*geometric(.96,n);o.Velocity*=decay(.96,n);
  o.Scale*=float2(1+length(o.Velocity)*.25,1)*smooth(r);
  if(dot(o.Velocity,o.Velocity)>.0001)o.Rotation=atan2(o.Velocity.y,o.Velocity.x);o.Color=1;
 }
 else if(kernel==8)
 {
  float2 drag=s.Aux.w==2?s.D0.xx:float2(.93*.97,.93*.99);
  o.Pos+=s.PV.zw*float2(geometric(drag.x,n),geometric(drag.y,n));o.Velocity*=float2(decay(drag.x,n),decay(drag.y,n));
  if(s.Aux.w==2)o.Scale*=pow(max(.000001,s.D0.y),duration-remaining+1);
  else{o.Scale*=smooth(r);if(dot(o.Velocity,o.Velocity)>.0001)o.Rotation=atan2(o.Velocity.y,o.Velocity.x);}
  o.Color=1;
 }
 else if(kernel==10)
 {
  float4 a=s.D0,b=s.D1,c=s.D2,d=s.D3;
  if(s.Aux.w==11)
  {
   if(elapsed<c.z){o.Color=0;return o;}
   float life=duration-c.z,ticks=elapsed-c.z+1;
   o.Pos=b.xy+b.zw*pow(saturate(ticks/c.x),c.y);
   float previousElapsed=elapsed-Clock.w;
   float2 last=n<1.5 || previousElapsed<c.z?s.PV.xy:b.xy+b.zw*pow(saturate((previousElapsed-c.z+1)/c.x),c.y);
   o.Velocity=o.Pos-last;
   float age=saturate((ticks-1)/life);o.Scale*=lerp(a.y,1,pow(max(0,1-age),a.x));
   o.Color=quant(quant(quant(min(1,ticks/life/a.z))*(1-age))*a.w);
  }
  else if(s.Aux.w==4)
  {
   float age=saturate(elapsed/duration);o.Scale*=lerp(a.y,1,pow(max(0,1-age),a.x));
   o.Color=quant(quant(quant(min(1,(age+1/duration)/a.z))*(1-age))*a.w);
  }
  else if(s.Aux.w==0)
  {
   o.Pos+=s.PV.zw*geometric(.94,n);o.Velocity*=decay(.94,n);o.Scale*=r;o.Color=r;
   if(dot(o.Velocity,o.Velocity)>.0001)o.Rotation=atan2(o.Velocity.y,o.Velocity.x);
  }
  else
  {
   float progress=saturate((elapsed+1)/duration),previous=saturate((elapsed-Clock.w+1)/duration);
   float4 settings=float4(b.y,b.z,c.x,b.w),angular=float4(b.x,d.x,0,0);
   o.Pos=orbitLimited(a,settings,angular,progress,c.x*n,10);
   float2 last=n<1.5?s.PV.xy:orbitLimited(a,settings,angular,previous,c.x*(n-1),10);o.Velocity=o.Pos-last;
   o.Rotation=atan2(o.Velocity.y,o.Velocity.x);
   o.Scale*=float2(1+length(o.Velocity)*c.y,1)*lerp(1,c.z,progress);o.Color=quant(quant(min(1,progress/c.w))*r);
  }
 }
 else if(kernel==11)
 {
  float progress=saturate((elapsed+1)/duration),previous=saturate((elapsed-Clock.w+1)/duration);
  float4 a=s.D0,b=s.D1;
  float4 angular=float4(Orbit1.x,b.x,0,0),oldAngular=float4(PreviousOrbit1.x,b.x,0,0);
  float2 local=orbit(a,Orbit0,angular,progress,Prefix.z-s.Integral.z);
  float2 last=n<1.5?float2(s.D1.z,s.D1.w):orbit(a,PreviousOrbit0,oldAngular,previous,Prefix.w-s.Integral.z);
  o.Pos=local+OwnerPosition.xy;o.Velocity=local-last;speed=length(o.Velocity);
  if(speed>.001)o.Rotation=atan2(o.Velocity.y,o.Velocity.x);
  o.Scale*=float2(1+speed*Orbit1.w,1)*lerp(Orbit1.z,1,r);o.Color=saturate((1-r)/max(.001,Orbit1.y))*r;
 }
 else if(kernel==12)
 {
  float age=s.D1.x+RateClock-s.Birth.z,progress=saturate(age/duration);
  float k=rateStepsBelow(s,.8,n),half=rateStepsBelow(s,.5,n),q=.95,blend=1-s.D0.w;
  float2 target=s.D0.xy,v0=s.PV.zw;
  if(n<=k){o.Pos+=target*geometric(q,n)+(v0-target)*geometric(q*blend,n);o.Velocity=decay(q,n)*(target+(v0-target)*decay(blend,n));}
  else
  {
   float2 tk=target*decay(q,k),vk=decay(q,k)*(target+(v0-target)*decay(blend,k));float m=n-k;
   o.Pos+=target*geometric(q,k)+(v0-target)*geometric(q*blend,k)+tk*m+(vk-tk)*geometric(blend,m);
   o.Velocity=tk+(vk-tk)*decay(blend,m);
  }
  o.Scale*=decay(.95,half)*float2(decay(1-.2*s.D0.z,n),decay(1+.2*s.D0.z,n));
  o.Rotation=atan2(o.Velocity.y,o.Velocity.x)+1.570796327;o.Color=s.Color*(1-progress*progress*progress);
  if(age-RateStep>=duration)o.Color=0;
 }
 o.Color=quant(o.Color);return o;
}
Pixel vertex(Q q,Seed seed,int kernel)
{
 Value v=evaluate(seed,kernel);Pixel o;o.UV=q.UV;o.Color=v.Color;if(kernel<=1)o.Color.a*=FireAlpha;
 if(!any(v.Color)){o.Position=0;return o;}
 float cs=cos(v.Rotation),sn=sin(v.Rotation);float2 local=q.Position.xy*v.Scale;
 local=float2(local.x*cs-local.y*sn,local.x*sn+local.y*cs);
 o.Position=mul(float4(v.Pos+local+Offset,0,1),Transform);o.Position.w=seed.Depth;return o;
}
float4 shade(Pixel p):COLOR0{return tex2D(Texture,p.UV)*p.Color;}
Pixel VSFire(Q q,Seed s){return vertex(q,s,0);}
technique Fire{pass FirePass{VertexShader=compile vs_3_0 VSFire();PixelShader=compile ps_3_0 shade();}}
Pixel VSAdditiveFire(Q q,Seed s){return vertex(q,s,1);}
technique AdditiveFire{pass AdditiveFirePass{VertexShader=compile vs_3_0 VSAdditiveFire();PixelShader=compile ps_3_0 shade();}}
Pixel VSBlood(Q q,Seed s){return vertex(q,s,2);}
technique Blood{pass BloodPass{VertexShader=compile vs_3_0 VSBlood();PixelShader=compile ps_3_0 shade();}}
Pixel VSCosmic(Q q,Seed s){return vertex(q,s,3);}
technique Cosmic{pass CosmicPass{VertexShader=compile vs_3_0 VSCosmic();PixelShader=compile ps_3_0 shade();}}
Pixel VSFlameWard(Q q,Seed s){return vertex(q,s,5);}
technique FlameWard{pass FlameWardPass{VertexShader=compile vs_3_0 VSFlameWard();PixelShader=compile ps_3_0 shade();}}
Pixel VSTrail(Q q,Seed s){return vertex(q,s,6);}
technique Trail{pass TrailPass{VertexShader=compile vs_3_0 VSTrail();PixelShader=compile ps_3_0 shade();}}
Pixel VSBloodOrb(Q q,Seed s){return vertex(q,s,7);}
technique BloodOrb{pass BloodOrbPass{VertexShader=compile vs_3_0 VSBloodOrb();PixelShader=compile ps_3_0 shade();}}
Pixel VSUnlimited(Q q,Seed s){return vertex(q,s,8);}
technique Unlimited{pass UnlimitedPass{VertexShader=compile vs_3_0 VSUnlimited();PixelShader=compile ps_3_0 shade();}}
Pixel VSBrimstone(Q q,Seed s){return vertex(q,s,10);}
technique Brimstone{pass BrimstonePass{VertexShader=compile vs_3_0 VSBrimstone();PixelShader=compile ps_3_0 shade();}}
Pixel VSSpiral(Q q,Seed s){return vertex(q,s,11);}
technique Spiral{pass SpiralPass{VertexShader=compile vs_3_0 VSSpiral();PixelShader=compile ps_3_0 shade();}}
Pixel VSWarbanner(Q q,Seed s){return vertex(q,s,12);}
technique Warbanner{pass WarbannerPass{VertexShader=compile vs_3_0 VSWarbanner();PixelShader=compile ps_3_0 shade();}}

