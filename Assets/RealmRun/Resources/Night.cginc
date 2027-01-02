// The light of a gate that has its own mood: dark stone, warm pools under the torches, and a pale glow at the far end that everybody
// stands out against. Night.cs says how each gate is lit. Where it says nothing _Night is 0, and the plain light in Figure.shader stands.
#ifndef REALMRUN_NIGHT
#define REALMRUN_NIGHT
float _Night;
float4 _NightFill, _NightMoon;   // what the stone gets in the shade, and under the open sky
float4 _NightFire, _NightEmber;  // a torch close by, with its reach in metres in the alpha (0: no torches), and the same light where it runs out
float4 _NightGlow, _NightMist;   // the far end of the hall, and the mist away from it
float4 _NightRift;               // what shines up out of a pit, and in the alpha how much of the pit is lost in it
float _NightWet;                 // how much the floor shines
float4 _NightHero, _NightAura;   // where he runs, and the light he carries, with its reach in the alpha
float4 _NightSight;              // how many metres ahead of him the torches catch, how thick the dark is, and from where to where it closes
float _NightPierce;              // how much of an edge still shows through the dark
#define NIGHT_LAMPS 5
float _NightLamps; float4 _NightLampAt[NIGHT_LAMPS], _NightLampColor[NIGHT_LAMPS]; // what flares up in a fight: where, with its reach in the alpha, and its colour. Alpha 1: it runs right across the hall

// Mist has the colour of what is behind it, so the hall runs out into the sky without a seam
float3 NightMist(float3 to) { float2 off = float2(to.x * 1.9, (to.y + 0.03) * 3.4); return lerp(_NightMist.rgb, _NightGlow.rgb, exp(-dot(off, off) * 2.6) * saturate(to.z * 4)); }
float NightFog(float depth, float spared) { return max((1 - exp(-max(0, depth - 9) * _NightSight.y)) * (0.80 - 0.45 * spared), smoothstep(_NightSight.z, _NightSight.w, depth) * (1 - 0.7 * spared * _NightPierce)); } // spared: people stay dark against the glow, and a pit's rim burns through the dark

// A torch is out until he comes near. Then it catches, flares and burns. Night.Kindled is the same for the flame itself
float NightKindled(float ahead) { float k = saturate((_NightSight.x - ahead) / 5); k = k * k * (3 - 2 * k); return k * (1 + 2.6 * k * (1 - k)); }

float NightHash(float2 p) { return frac(sin(dot(p, float2(127.1, 311.7))) * 43758.5453); }
float NightNoise(float2 p) { float2 i = floor(p), f = frac(p); f = f * f * (3 - 2 * f); return lerp(lerp(NightHash(i), NightHash(i + float2(1, 0)), f.x), lerp(NightHash(i + float2(0, 1)), NightHash(i + 1), f.x), f.y); }

float3 NightSky(float3 to)
{
    float2 q = to.xz / max(0.2, to.y + 0.35); float cloud = NightNoise(q * 2.2 + _Time.y * 0.01) * 0.6 + NightNoise(q * 5.1 + 3.7) * 0.4;
    float3 c = lerp(NightMist(to), _NightMist.rgb * (0.35 + 0.75 * cloud), smoothstep(0.02, 0.34, to.y + (cloud - 0.5) * 0.12));
    float2 g = q * 60; float2 o = frac(g) - 0.5; return c + step(0.965, NightHash(floor(g))) * saturate(1 - length(o) * 4) * smoothstep(0.12, 0.34, to.y) * 0.7;
}

// The light he carries, as it falls on whoever his next cut is for
float3 ByHero(float3 base, float3 n, float3 at, float rim)
{
    float3 to = normalize(_NightHero.xyz + float3(0, 1.1, 0) - at); float faces = saturate(dot(n, to));
    return _NightAura.rgb * (base * (0.2 + 1.1 * faces) + rim * (0.3 + 1.3 * saturate(dot(n, to) + 0.7)));
}

float3 ByNight(float3 base, float3 n, float3 view, float3 at, float lit, float4 torch, float fire, float3 edge, float lift, float stone, float rim)
{
    float3 c = base * lerp(_NightFill.rgb, _NightMoon.rgb, lit) * lift; float flat_ = saturate(n.y * 4 - 3) * step(0.001, stone), sheen = flat_ * _NightWet;
    float wet = flat_ * smoothstep(0.30, 0.75, dot(base, 0.333)); // the slabs shine and the joints between them do not
    if (_NightFire.a > 0) for (int k = -1; k < 2; k += 2) // the nearest torch on each side, as by plain light
    {
        float along = at.z - torch.z * (k < 0 ? 0.25 : 0.75), nth = round(along / torch.z); float3 to = float3(k * torch.x - at.x, torch.y - at.y, nth * torch.z - along); float far = length(to); to /= far;
        float flick = 1 + 0.07 * sin(_Time.y * 13 + nth * 4.2 + k) + 0.04 * sin(_Time.y * 21 + nth), near = saturate(1 - far / _NightFire.a); near = min(near * near * (3 - 2 * near), 0.5) * NightKindled(nth * torch.z + torch.z * (k < 0 ? 0.25 : 0.75) - _NightHero.z);
        float3 color = lerp(_NightEmber.rgb, _NightFire.rgb, near) * near * flick; c += base * color * fire * (dot(n, to) * 0.5 + 0.5);
        c += color * (0.35 + wet) * sheen * pow(saturate(dot(n, normalize(to + view))), 18) * 0.9; // wet slabs
    }
    float3 flare = 0, shines = 0; for (int l = 0; l < NIGHT_LAMPS; l++) // what flares up
    {
        if (l >= _NightLamps) break; float4 lamp = _NightLampAt[l], shine = _NightLampColor[l]; float3 to = lamp.xyz - at; to.x *= 1 - shine.a; float away = dot(to, to), near = saturate(1 - away / (lamp.w * lamp.w)); near *= near; to /= sqrt(away + 0.01);
        flare += shine.rgb * near * (dot(n, to) * 0.5 + 0.5); shines += shine.rgb * near * (0.12 + wet) * sheen * pow(saturate(dot(n, normalize(to + view))), 24) * 0.35;
    }
    c += base * flare / (1 + 0.45 * max(flare.r, max(flare.g, flare.b))) + shines / (1 + shines); // however much comes together, the stone keeps its colour and its joints
    float3 off = at - _NightHero.xyz; float aura = saturate(1 - length(off) / _NightAura.a); c += base * _NightAura.rgb * aura * aura * step(0.001, stone);
    float far = 1 - saturate(dot(n, view)); c += NightMist(float3(-view.x * 1.5, 0, -view.z)) * sheen * (0.3 + 0.7 * wet) * far * far * 0.62; // the far glow lies on the wet stone: a pale path, and whoever is on it stands out dark
    if (at.y < -0.03 && _NightRift.a > 0) // a pit: its broken rim burns, and the light dies on the way down into nothing
    {
        float down = -at.y, wisp = NightNoise(float2(at.x + at.z, down * 0.7 - _Time.y * 0.35) * 1.3) * 0.6 + NightNoise(float2(at.x - at.z, down * 1.6 - _Time.y * 0.6) * 2.9) * 0.4;
        float3 deep = _NightRift.rgb * (exp(-down * 1.5) * (0.35 + 1.5 * dot(base, 0.333)) + smoothstep(0.45, 0.85, wisp) * 0.30 * exp(-down * 0.45)) + _NightMist.rgb * 0.16; c = lerp(c, deep, _NightRift.a);
    }
    return c + edge * rim * (0.55 + 0.45 * saturate(n.y + 0.3));
}
#endif
