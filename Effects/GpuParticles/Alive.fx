texture State1;sampler S:register(s0)=sampler_state{Texture=<State1>;MinFilter=Point;MagFilter=Point;MipFilter=Point;AddressU=Clamp;AddressV=Clamp;};
struct Q{float3 Position:POSITION0;float2 UV:TEXCOORD0;};struct P{float4 Position:POSITION0;float2 UV:TEXCOORD0;};
P VS(Q q){P p;p.Position=float4(q.Position.xy*float2(2,-2),0,1);p.UV=q.UV;return p;}
float4 PS(P p):COLOR0
{
 float group=floor(p.UV.x*32);float4 bits=0;
 for(int i=0;i<32;i++){float index=group*32+i;float2 uv=float2(fmod(index,32)+.5,floor(index/32)+.5)/32;
 float alive=tex2Dlod(S,float4(uv,0,0)).w>0?1:0;float v=alive*pow(2,fmod(i,8));
 if(i<8)bits.x+=v;else if(i<16)bits.y+=v;else if(i<24)bits.z+=v;else bits.w+=v;}
 return bits/255;
}
technique Alive{pass P0{VertexShader=compile vs_3_0 VS();PixelShader=compile ps_3_0 PS();}}
