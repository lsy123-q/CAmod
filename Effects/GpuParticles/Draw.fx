texture State0,State1,State2,Control;
sampler P:register(s0)=sampler_state{Texture=<State0>;MinFilter=Point;MagFilter=Point;MipFilter=Point;AddressU=Clamp;AddressV=Clamp;};
sampler S:register(s1)=sampler_state{Texture=<State1>;MinFilter=Point;MagFilter=Point;MipFilter=Point;AddressU=Clamp;AddressV=Clamp;};
sampler C:register(s2)=sampler_state{Texture=<State2>;MinFilter=Point;MagFilter=Point;MipFilter=Point;AddressU=Clamp;AddressV=Clamp;};
sampler D:register(s3)=sampler_state{Texture=<Control>;MinFilter=Point;MagFilter=Point;MipFilter=Point;AddressU=Clamp;AddressV=Clamp;};
sampler Texture:register(s0);
float4x4 Transform;float2 Offset;float2 LightOrigin,LightSize;float LightMode;
struct Q{float3 Position:POSITION0;float2 UV:TEXCOORD0;};struct Seed{float2 Cell:NORMAL0;};
struct Pixel{float4 Position:POSITION0;float2 UV:TEXCOORD0;float4 Color:TEXCOORD1;};
Pixel DrawVertex(Q q,Seed seed)
{
 Pixel o;float4 color=tex2Dlod(C,float4(seed.Cell,0,0));float4 state=tex2Dlod(S,float4(seed.Cell,0,0));
 if(!any(color)){o.Position=0;o.Color=0;o.UV=0;return o;}
 float2 pos=tex2Dlod(P,float4(seed.Cell,0,0)).xy;
 float cs=cos(state.z),sn=sin(state.z);float2 local=q.Position.xy*state.xy;local=float2(local.x*cs-local.y*sn,local.x*sn+local.y*cs);
 o.Position=mul(float4(pos+local+Offset,0,1),Transform);o.Position.w=tex2Dlod(D,float4(seed.Cell,0,0)).y;o.UV=q.UV;o.Color=color;return o;
}
float4 Shade(Pixel p):COLOR0{return tex2D(Texture,p.UV)*p.Color;}
Pixel LightVertex(Q q,Seed seed)
{
 Pixel o;float4 color=tex2Dlod(C,float4(seed.Cell,0,0));float2 pos=tex2Dlod(P,float4(seed.Cell,0,0)).xy;
 float2 tile=floor(pos/16)-LightOrigin;float2 pixel=tile+.5+q.Position.xy;
 o.Position=float4(pixel/LightSize*float2(2,-2)+float2(-1,1),0,1);
 o.UV=q.UV;o.Color=LightMode==2?float4(.65,.02,.02,1):color;
 if(!any(color) || (LightMode==3 && tex2Dlod(D,float4(seed.Cell,0,0)).z>1)){o.Position=0;o.Color=0;}return o;
}
float4 LightPixel(Pixel p):COLOR0{return p.Color;}
technique Draw {pass DrawPass{VertexShader=compile vs_3_0 DrawVertex();PixelShader=compile ps_3_0 Shade();}}
technique Light {pass LightPass{VertexShader=compile vs_3_0 LightVertex();PixelShader=compile ps_3_0 LightPixel();}}
