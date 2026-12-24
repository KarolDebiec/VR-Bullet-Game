#ifndef BLOCK_WAVE_INCLUDED
#define BLOCK_WAVE_INCLUDED
// A change that runs through the world as a sphere, one block at a time. BlockWave.cs drives it.
float4 _WaveCentre; // where it starts, and in w how far it has got
float4 _WaveLook; // block size, how ragged the front is, how long one block takes, side of the whole level
half4 _WaveColor;

float WaveHash(float3 cell)
{
    float3 p = frac(cell * float3(0.1031, 0.1030, 0.0973));
    p += dot(p, p.yxz + 33.33);
    return frac((p.x + p.y) * p.z);
}

// How far the block at this point has changed, and how far from its middle the point is. Both 0 to 1.
float2 WaveBlock(float3 worldPos, half3 normal, float size)
{
    float3 p = worldPos / size + float3(0.37, 0.41, 0.43); // keeps floors and walls off the seams
    float3 cell = floor(p);
    float3 inside = abs(p - cell - 0.5) * step(abs(normal), 0.7); // only across the surface, not into it
    float reached = _WaveCentre.w - WaveHash(cell) * _WaveLook.y
        - distance((cell + 0.5 - float3(0.37, 0.41, 0.43)) * size, _WaveCentre.xyz);
    return float2(saturate(reached / _WaveLook.z), 2 * max(inside.x, max(inside.y, inside.z)));
}

// Cuts away what is not there (yet, or any more) and returns how brightly the rest glows.
// Side 1 arrives and -1 leaves, so the two together always cover the surface exactly once. 0 is left alone.
half WaveCut(float3 worldPos, half3 normal, half side)
{
    float2 block = WaveBlock(worldPos, normal, _WaveLook.x);
    clip(side == 0 ? 1 : (block.x * 1.001 - 0.0005 - block.y) * side);
    half busy = saturate(block.x * (1 - block.x) * 5);
    half rim = 1 - smoothstep(0.06, 0.3, abs(block.x - block.y));
    return abs(side) * busy * saturate(0.25 + rim);
}
#endif
