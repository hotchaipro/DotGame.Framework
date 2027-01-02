# Shaders

A [`Shader`](../api/Framework/Shader.md) changes how sprites draw. You write it once in
[Slang](https://shader-slang.org/), and the content pipeline compiles it for every platform: SPIR-V,
DXIL and Metal on desktop, Metal on iOS, and GLSL ES on the web and Android.

Most effects need only a pixel shader. The sprite batch's own vertex shader runs before it.

## Writing one

Add the file to your project:

```xml
<ItemGroup>
  <ShaderContent Include="Content\Shaders\*.slang" />
</ItemGroup>
```

A pixel shader receives each pixel's sprite color, texture coordinate and
[per-sprite data](#values-that-differ-per-sprite). This one, `Content/Shaders/wave.slang`, makes
sprites wave:

```slang
uniform float Time;

Sampler2D SpriteTextureSampler;

struct VertexShaderOutput
{
    float4 Position : SV_POSITION;
    float4 Color : COLOR0;
    float2 TextureCoordinate : TEXCOORD0;
    float4 CustomData : TEXCOORD1;
};

[shader("pixel")]
float4 psMain(VertexShaderOutput input) : SV_Target
{
    float2 p = input.TextureCoordinate;
    p.x += sin((p.y * 40.0f) + (Time * 4.0f)) * 0.01f;

    return SpriteTextureSampler.Sample(p) * input.Color;
}
```

Textures are premultiplied, so a shader that changes a pixel's color works on its color divided by
its alpha, and multiplies the alpha back in.

## Using one

Load it like any content, and draw with it in a `UseShader` scope, which goes back to the shader before
it when it ends. Look up parameters once, by their names and types in the shader, and set them before drawing, as
they apply to everything drawn with it:

```csharp
protected override async Task OnStart()
{
    this.wave = await this.Content.LoadAsync<Shader>("Shaders/wave");
    this.time = this.wave.GetParameter<float>("Time");
}

protected override void OnDraw()
{
    var spriteBatch = this.Graphics.SharedSpriteBatch;

    this.time.SetValue((float)this.Time.Total.TotalSeconds);

    using var batch = spriteBatch.Begin();
    using (spriteBatch.UseShader(this.wave))
    {
        spriteBatch.Draw(this.texture, Vector2.Zero, Color.White);
    }
}
```

A parameter is a `uniform` at the top level of the shader, and both its name and its type are checked,
the same on every platform:

- `GetParameter<T>` takes a `float`, `int`, `Vector2` or `Vector4`, for a parameter declared as `float`,
  `int`, `float2` or `float4`. Any other type is a build error (rule DG0008).
- It throws an `ArgumentException` for a name the shader doesn't declare, where case matters, and an
  `InvalidOperationException` if the shader declares another type.
- `SetValue` then takes that type alone, so a value of the wrong one doesn't compile.
- A parameter the shader declares but doesn't use can be set, and does nothing. So you can comment out
  the code that uses one without touching the game's.

The checks are all in `GetParameter`. Setting a value costs nothing extra, and allocates nothing.

Scopes nest, and cost nothing until a sprite needs the change. Sprites either
side of a change can't share a draw, as with a change of texture.

## Values that differ per sprite

A shader's parameters apply to everything drawn with it, so giving sprites different settings that way
would take a draw for each. Instead, pass [`ShaderCustomData`](../api/Framework/ShaderCustomData.md) with
each sprite: four values the shader reads as `TEXCOORD1`. These sprites each have their own settings,
and still draw in one draw call:

```csharp
using var batch = spriteBatch.Begin();
using (spriteBatch.UseShader(this.wave))
{
    for (int i = 0; i < 12; i++)
    {
        // The sample's wave.slang reads x as the wave's size and y as its phase
        var data = new ShaderCustomData(0.01f, i / 12f, 0, 0);
        spriteBatch.Draw(this.texture, new Vector2(i * 40, 0), Color.White, customData: data);
    }
}
```

The default sprite shader ignores this data.

## A vertex shader of your own

A shader can have its own vertex shader too, to move or bend sprites. It runs for each sprite's four
corners, in place of the sprite batch's. Put it in the same file:

```slang
uniform float4x4 MatrixTransform;
uniform float2 Offset;

[shader("vertex")]
VertexShaderOutput vsMain(
    float4 position : POSITION0,
    float4 color : COLOR0,
    float2 textureCoordinate : TEXCOORD0,
    float4 customData : TEXCOORD1)
{
    position.xy += Offset;

    VertexShaderOutput output;
    output.Position = mul(position, MatrixTransform);
    output.Color = color;
    output.TextureCoordinate = textureCoordinate;
    output.CustomData = customData;
    return output;
}
```

- The position is in the game's coordinates. Multiply it by `MatrixTransform`, which the sprite batch
  sets, and which needs that name.
- Keep the inputs in this order, and the outputs as the pixel shader takes them.
- The shader's other parameters work in either stage, or in both.

## A trap: derivatives on the web

**Measure derivatives before any branch or early `return`.** The shader tools compile an early
`return` into a `do { ... } while (false)` loop for GLSL, and WebGL's `dFdx` and `dFdy` (Slang's `ddx`
and `ddy`) can return zero inside that loop, as they're undefined in non-uniform control flow. Any
derivative-based antialiasing then collapses to a hard edge on the web alone, while desktop draws
correctly.

So compute `ddx`, `ddy` and anything that samples with implicit derivatives at the top of the pixel
shader, and give the shader one `return` at the end, assigning a result in branches rather than
returning from them.

## See also

- [`Shader`](../api/Framework/Shader.md), [`ShaderParameter<T>`](../api/Framework/ShaderParameter-1.md)
- The framework sample's Shaders page
