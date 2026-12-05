"""Builds GooeyTestEmoji.ttf, the color font of the emoji golden image, so that image does not depend on the emoji font
of the machine, and so it has a flag, which the emoji font of Windows has none of.

Also builds GooeyTestLayers.ttf, a font with one color glyph whose COLR version 1 paint is smaller than its version 0
layers, as newer emoji fonts of Windows may have: HarfBuzz measures the paint, and Gooey draws the layers.

Run it from this folder with fontTools installed (4.63.0 built the committed file): python build-test-emoji-font.py
"""

from fontTools.fontBuilder import FontBuilder
from fontTools.pens.ttGlyphPen import TTGlyphPen

YELLOW, BLACK, RED, BLUE, PINK, TRANSLUCENT_RED, TEXT_COLOR = 0, 1, 2, 3, 4, 5, 0xFFFF

PALETTE = [
    (1.0, 0.8, 0.2, 1.0),
    (0.1, 0.1, 0.1, 1.0),
    (0.9, 0.1, 0.2, 1.0),
    (0.0, 0.35, 0.65, 1.0),
    (0.95, 0.45, 0.65, 1.0),
    (0.9, 0.1, 0.2, 0.5),
]


def polygon(*contours):
    pen = TTGlyphPen(None)
    for points in contours:
        pen.moveTo(points[0])
        for point in points[1:]:
            pen.lineTo(point)
        pen.closePath()
    return pen.glyph()


def rect(left, bottom, right, top):
    return [(left, bottom), (left, top), (right, top), (right, bottom)]


def octagon(left, bottom, right, top):
    cut = (right - left) * 3 // 10
    return [(left, bottom + cut), (left, top - cut), (left + cut, top), (right - cut, top), (right, top - cut),
            (right, bottom + cut), (right - cut, bottom), (left + cut, bottom)]


def diamond(left, bottom, right, top):
    x, y = (left + right) // 2, (bottom + top) // 2
    return [(left, y), (x, top), (right, y), (x, bottom)]


# Each color glyph: its advance and its layers, from the bottom up, as a shape and a palette index.
COLOR_GLYPHS = {
    "face": (1000, [
        (polygon(octagon(50, -150, 950, 750)), YELLOW),
        (polygon(rect(280, 380, 380, 540), rect(620, 380, 720, 540)), BLACK),
        (polygon(rect(280, 80, 720, 180)), RED),
    ]),
    "regionalS": (600, [(polygon(rect(50, 0, 550, 700)), BLUE), (polygon(rect(150, 300, 450, 400)), YELLOW)]),
    "regionalE": (600, [(polygon(rect(50, 0, 550, 700)), BLUE), (polygon(rect(250, 100, 350, 600)), YELLOW)]),
    "flagSE": (1200, [
        (polygon(rect(50, 0, 1150, 700)), BLUE),
        (polygon(rect(380, 0, 540, 700)), YELLOW),
        (polygon(rect(50, 270, 1150, 430)), YELLOW),
    ]),
    "man": (700, [(polygon(octagon(200, 400, 500, 700)), YELLOW), (polygon(rect(150, -100, 550, 380)), BLUE)]),
    "woman": (700, [(polygon(octagon(200, 400, 500, 700)), YELLOW), (polygon(diamond(100, -200, 600, 420)), PINK)]),
    "couple": (1100, [
        (polygon(octagon(150, 400, 450, 700), octagon(650, 400, 950, 700)), YELLOW),
        (polygon(rect(100, -100, 500, 380)), BLUE),
        (polygon(diamond(520, -200, 1080, 420)), PINK),
    ]),
    "heart": (1000, [(polygon(diamond(100, -100, 700, 600)), RED), (polygon(diamond(350, 50, 950, 750)), TRANSLUCENT_RED)]),
    # Painted in the color of the text only, so it is a plain glyph.
    "star": (1000, [(polygon(diamond(100, -100, 900, 700)), TEXT_COLOR)]),
    # A layer in the color of the text beside one in a color of its own, which is painted black.
    "bubble": (1000, [(polygon(rect(100, 0, 900, 600)), TEXT_COLOR), (polygon(octagon(300, 150, 700, 450)), RED)]),
}

CHARACTERS = {
    0x1F600: "face",
    0x1F1F8: "regionalS",
    0x1F1EA: "regionalE",
    0x1F468: "man",
    0x1F469: "woman",
    0x2764: "heart",
    0x2B50: "star",
    0x1F4AC: "bubble",
    0x200D: "joiner",
}


def build(path):
    glyphs = {".notdef": polygon(rect(100, 0, 500, 700)), "joiner": TTGlyphPen(None).glyph()}
    advances = {".notdef": 600, "joiner": 0}
    layers = {}
    for name, (advance, parts) in COLOR_GLYPHS.items():
        # A base glyph has no outline of its own, so the ink of a color glyph is that of its layers alone. The star is
        # painted in the color of the text only, so it is drawn from its outline.
        glyphs[name] = polygon(diamond(100, -100, 900, 700)) if name == "star" else TTGlyphPen(None).glyph()
        advances[name] = advance
        layers[name] = []
        for index, (shape, color) in enumerate(parts):
            layer = f"{name}.{index}"
            glyphs[layer] = shape
            advances[layer] = advance
            layers[name].append((layer, color))

    order = list(glyphs)
    builder = FontBuilder(1000, isTTF=True)
    builder.setupGlyphOrder(order)
    builder.setupCharacterMap(CHARACTERS)
    builder.setupGlyf(glyphs)
    table = builder.font["glyf"]
    builder.setupHorizontalMetrics({name: (advances[name], getattr(table[name], "xMin", 0)) for name in order})
    builder.setupHorizontalHeader(ascent=800, descent=-200)
    builder.setupNameTable({"familyName": "Gooey Test Emoji", "styleName": "Regular"})
    builder.setupOS2(sTypoAscender=800, sTypoDescender=-200, usWinAscent=800, usWinDescent=200)
    builder.setupPost()
    builder.addOpenTypeFeatures("""
        languagesystem DFLT dflt;
        feature ccmp {
            sub regionalS regionalE by flagSE;
            sub man joiner woman by couple;
        } ccmp;
    """)
    builder.setupCOLR(layers, version=0)
    builder.setupCPAL([PALETTE])
    builder.font["head"].created = builder.font["head"].modified = 0
    builder.font.recalcTimestamp = False
    builder.save(path)


def build_layers(path):
    order = [".notdef", "face", "dummy", "layer", "paint"]
    glyphs = {
        ".notdef": polygon(rect(100, 0, 500, 700)),
        "face": TTGlyphPen(None).glyph(),
        "dummy": TTGlyphPen(None).glyph(),
        "layer": polygon(rect(0, -200, 1000, 800)),
        "paint": polygon(rect(200, 0, 800, 600)),
    }
    builder = FontBuilder(1000, isTTF=True)
    builder.setupGlyphOrder(order)
    builder.setupCharacterMap({0x1F600: "face"})
    builder.setupGlyf(glyphs)
    table = builder.font["glyf"]
    builder.setupHorizontalMetrics({name: (1000, getattr(table[name], "xMin", 0)) for name in order})
    builder.setupHorizontalHeader(ascent=800, descent=-200)
    builder.setupNameTable({"familyName": "Gooey Test Layers", "styleName": "Regular"})
    builder.setupOS2(sTypoAscender=800, sTypoDescender=-200, usWinAscent=800, usWinDescent=200)
    builder.setupPost()
    paint = {"Format": 10, "Glyph": "paint", "Paint": {"Format": 2, "PaletteIndex": 0, "Alpha": 1.0}}
    builder.setupCOLR({"dummy": [("layer", 0)], "face": paint})
    # fontTools gives a glyph either layers or a paint, so the layers are built for another glyph and then moved.
    builder.font["COLR"].table.BaseGlyphRecordArray.BaseGlyphRecord[0].BaseGlyph = "face"
    builder.setupCPAL([PALETTE])
    builder.font["head"].created = builder.font["head"].modified = 0
    builder.font.recalcTimestamp = False
    builder.save(path)


build("GooeyTestEmoji.ttf")
build_layers("GooeyTestLayers.ttf")
