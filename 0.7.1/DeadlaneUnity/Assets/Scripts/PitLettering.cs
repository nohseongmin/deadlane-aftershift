using System.Collections.Generic;
using UnityEngine;

// The Relay Plate metrics are in atlas order: UTF-16 code unit, then native-pixel advance.
public sealed class PitLettering
{
    const int Cell = 16;
    const int LineAdvance = 15;
    readonly Texture2D atlas;
    readonly Dictionary<char, Glyph> glyphs = new Dictionary<char, Glyph>();
    struct Glyph { public Rect uv; public int advance; }

    public PitLettering()
    {
        atlas = Resources.Load<Texture2D>("Art/ironType");
        var metrics = Resources.Load<TextAsset>("Art/ironMetrics");
        if (!atlas || !metrics) throw new System.InvalidOperationException("Relay Plate atlas or metrics are missing.");
        var data = metrics.bytes;
        if (data.Length % 3 != 0 || atlas.width % Cell != 0 || atlas.height % Cell != 0 ||
            data.Length / 3 > (atlas.width / Cell) * (atlas.height / Cell))
            throw new System.InvalidOperationException("Relay Plate metrics do not match the atlas.");
        int columns = atlas.width / Cell;
        for (int p = 0; p < data.Length; p += 3) {
            int i = p / 3;
            glyphs.Add((char)(data[p] | data[p+1] << 8), new Glyph {
                advance = data[p+2],
                uv = new Rect((i%columns)*Cell/(float)atlas.width, 1-(i/columns+1)*Cell/(float)atlas.height,
                    Cell/(float)atlas.width, Cell/(float)atlas.height)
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

    public void Ink(float x, float y, string value, Color color, int size = 1, float width = float.PositiveInfinity)
    {
        if (!PitCanvas.Painting || string.IsNullOrEmpty(value)) return;
        float left=Mathf.Round(x), pen=left, top=Mathf.Round(y);
        foreach(char c in value) {
            if(c=='\r')continue;
            if (c=='\n') { pen=left; top+=LineAdvance*size; continue; }
            var glyph=Find(c);
            if (pen>left && pen+glyph.advance*size>left+width) { pen=left; top+=LineAdvance*size;if(c==' ')continue; }
            if(c!=' ')PitCanvas.Draw(new Rect(pen,top,Cell*size,Cell*size),atlas,color,glyph.uv);
            pen+=glyph.advance*size;
        }
    }
}
