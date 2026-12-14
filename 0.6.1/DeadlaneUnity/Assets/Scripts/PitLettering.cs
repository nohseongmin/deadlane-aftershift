using System.Collections.Generic;
using UnityEngine;

// Pixel positions and horizontal advances come from the original 1-bit BDF strikes.
public sealed class PitLettering
{
    const int Cell = 16;
    readonly Texture2D atlas;
    readonly Dictionary<char, Glyph> glyphs = new Dictionary<char, Glyph>();
    struct Glyph { public Rect uv; public int advance; }

    public PitLettering()
    {
        atlas = Resources.Load<Texture2D>("Art/ironType");
        var data = Resources.Load<TextAsset>("Art/ironMetrics").bytes;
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
        int line = 0, widest = 0;
        foreach (char c in value) {
            if (c == '\n') { widest = Mathf.Max(widest,line); line=0; }
            else line += Find(c).advance;
        }
        return Mathf.Max(widest,line);
    }

    public void Ink(float x, float y, string value, Color color, int size = 1, float width = float.PositiveInfinity)
    {
        if (Event.current.type != EventType.Repaint || string.IsNullOrEmpty(value)) return;
        var old = GUI.color;
        GUI.color=color;
        float left=Mathf.Round(x), pen=left, top=Mathf.Round(y);
        foreach(char c in value) {
            if (c=='\n') { pen=left; top+=13*size; continue; }
            var glyph=Find(c);
            if (pen>left && pen+glyph.advance*size>left+width) { pen=left; top+=13*size; }
            if(c!=' ')GUI.DrawTextureWithTexCoords(new Rect(pen,top,Cell*size,Cell*size),atlas,glyph.uv);
            pen+=glyph.advance*size;
        }
        GUI.color=old;
    }
}
