# Shaders

HLSL for shader model 3 (Direct3D 9). `build.ps1` compiles all entry points with `fxc`. For a newer API, port the sampling calls; the math stays the same.

The depth shaders assume a **Z-up world in metres with sea level at `z = 0`**. For a Y-up engine, swap the axes before uploading the camera vectors and positions.

## color_grade.hlsl

`ps_3_0`, entry `Pixel`. `s0` frame.

| Register | Value |
|---|---|
| `c0` | saturation, contrast, shadow lift |
| `c1`, `c2` | rgb tint for shadows and highlights |
| `c3` | strength `0..1`, half-texel offset in `yz` |

## depth_post.hlsl

`ps_3_0`. Samplers: `s0` frame, `s1` depth, `s2` shade, `s3` near glow, `s4` wide glow, `s5` rays, `s6` noise (`SnowNoise.Pixels`, wrapping).

| Register | Value |
|---|---|
| `c0` | `1/m00, 1/m11, m20, m21` of the projection matrix |
| `c1` | `m32, m22, 1/width, 1/height` |
| `c2..c5` | camera right, up, forward, position |
| `c6` | source texel size, blur direction |
| `c7` | direction to the sun, strength |
| `c8` | sun position on screen, visibility, aspect ratio |
| `c9` | sun color, time in seconds |
| `c10` | bloom, rays, soft shadows, haze |
| `c11` | water, vibrance, sharpness, `1` if depth is available |
| `c12` | fog color, draw distance |

Pass order:

| # | Entry | Input | Target size |
|---|---|---|---|
| 1 | `Occlusion` | depth | 1/2 |
| 2 | `Smooth` twice (x, y) | shade | 1/2 |
| 3 | `Bright`, then `Blur` x and y | frame | 1/4 |
| 4 | `Blur` twice more for the wide glow | near glow | 1/8 |
| 5 | `Rays`, then `Blur` | frame, depth | 1/4 |
| 6 | `Final` | all of the above | full |

Passes 1-5 can be skipped when the matching strength is zero. Copy the frame to a texture before `Final`, and unbind the depth surface while sampling it.

## world_snow.hlsl

`vs_3_0` entry `Vertex` (full-screen quad) and `ps_3_0` entry `Pixel`, alpha blended. Samplers: `s0` depth, `s1` noise, `s2` roof map (64 x 64 m of topmost surface heights around the player, wrapping).

| Register | Value |
|---|---|
| `c0..c5` | same as above |
| `c6` | amount, sea level, roof-map radius, max opacity |
| `c7` | light color |
| `c8`, `c9` | fog color; fog start, end, enabled |
| `c10` | player position |
| `c12..c27` | up to 16 character positions to cut out |
| `c28..c63` | up to 12 vehicle boxes, 3 rows each |

Fill unused capsule slots with a far-away position and unused boxes with rows that put every point outside.
