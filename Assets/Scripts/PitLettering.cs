using System.Collections.Generic;
using UnityEngine;

// The Relay Plate metrics are in atlas order: UTF-16 code unit, then native-pixel advance.
public sealed class PitLettering
{
    readonly int cell;
    readonly Texture2D atlas;
    readonly Dictionary<char, Glyph> glyphs = new Dictionary<char, Glyph>();
    struct Glyph { public Rect uv; public int advance; }

    public PitLettering(string textureName, string metricsName, int cellSize)
    {
        cell = cellSize;
        atlas = Resources.Load<Texture2D>("Art/"+textureName);
        var metrics = Resources.Load<TextAsset>("Art/"+metricsName);
        if (!atlas || !metrics) throw new System.InvalidOperationException("Missing font resources for "+textureName);
        var data = metrics.bytes;
        if (data.Length % 3 != 0 || atlas.width % cell != 0 || atlas.height % cell != 0 ||
            data.Length / 3 > (atlas.width / cell) * (atlas.height / cell))
            throw new System.InvalidOperationException("Relay Plate metrics do not match the atlas.");
        int columns = atlas.width / cell;
        for (int p = 0; p < data.Length; p += 3) {
            int i = p / 3;
            glyphs.Add((char)(data[p] | data[p+1] << 8), new Glyph {
                advance = data[p+2],
                uv = new Rect((i%columns)*cell/(float)atlas.width, 1-(i/columns+1)*cell/(float)atlas.height,
                    cell/(float)atlas.width, cell/(float)atlas.height)
            });
        }
    }

    Glyph Find(char c) => glyphs.TryGetValue(c, out var g) ? g : glyphs['?'];

    public int Width(string value)
    {
        if (string.IsNullOrEmpty(value)) return 0;
        int line = 0, widest = 0;
        foreach (char c in value) {
            if (c == '\n') { widest = Mathf.Max(widest,line); line=0; }
            else if(c!='\r') line += Find(c).advance;
        }
        return Mathf.Max(widest,line);
    }

    public void Ink(float x, float y, string value, Color color, float width = float.PositiveInfinity)
    {
        if (!PitCanvas.Painting || string.IsNullOrEmpty(value)) return;
        float left=Mathf.Round(x), pen=left, top=Mathf.Round(y);
        foreach(char c in value) {
            if(c=='\r')continue;
            if (c=='\n') { pen=left; top+=cell-1; continue; }
            var glyph=Find(c);
            if (pen>left && pen+glyph.advance>left+width) { pen=left; top+=cell-1;if(c==' ')continue; }
            if(c!=' ')PitCanvas.Draw(new Rect(pen,top,cell,cell),atlas,color,glyph.uv);
            pen+=glyph.advance;
        }
    }
}
