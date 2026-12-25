# Cennet

**[Tarayıcıda oyna](https://emremct.github.io/cennet/)** · **[Play in English](https://emremct.github.io/cennet/?lang=en)** (computer, tablet or phone; best with sound)

*cennet* (n., Turkish): paradise. Also a woman's name.

![Title](docs/title.jpg)

A short game about Cennet, who listens to everyone all day and draws at night. The real world is three-dimensional and lit by one lamp. The world inside her is made of ink, and you draw it with her. Nothing in it can be lost or failed. It takes about twenty minutes. It is written in Turkish and opens in Turkish; the title page and the menu switch it to English.

| | |
|---|---|
| ![](docs/night.jpg) | **Night.** Everyone has gone home. A lamp, a sheet of paper, and you. |
| ![](docs/line.jpg) | **I. The Line.** She walks wherever you draw. |
| ![](docs/listener.jpg) | **II. The Listener.** Three people, three masks, three knots. She keeps the thread. |
| ![](docs/courtyard.jpg) | **The Courtyard.** One page for everyone who ever came to her. |
| ![](docs/labyrinth.jpg) | **III. The Labyrinth.** It opens only while she breathes out. |
| ![](docs/child.jpg) | **IV. The Child.** Whatever one hand draws, the other hand finishes. |
| ![](docs/tear.jpg) | **The Tear.** For once, her own. |
| ![](docs/colour.jpg) | **V. Colour.** Somebody finally asks how she is. |
| ![](docs/portrait.jpg) | **The Portrait.** Every line you drew comes back and finds its place in her face. |

## Controls

**Drawing.** Hold the mouse button, a finger or Space, and draw.

**The knots and the labyrinth.** A golden ring shows where your hand is. Take hold of the glowing bead and lead it along the thread; in the labyrinth, press and hold and draw your light towards the glowing gate (arrow keys and A D work too).

**The courtyard.** Tap or click where you want to go, or use W A S D. Drag to look around (or Q and E). Columns of light stand under the pages you are looking for, sparks on the water lead to the nearest one, and an arrow appears when it is out of the picture.

**Everywhere.** **Esc** or **M**, or the sign in the top right corner, opens the menu: chapters, language, sound. **F**, or the sign next to it, makes the game fullscreen. On a phone, hold it sideways. Safari on the iPhone has no fullscreen button; add the page to your Home Screen instead and it opens without the browser around it.

If your hand hesitates, a dotted line shows one way to do it. It is never the only way.

## About the story

The game is inspired by Cennet Büşra Gültekin Yıldırım, a psychological counsellor, art therapist and illustrator. **The story is invented**, and so are the people in it and everything they say. **The drawings were made in code for this game; they are not her artworks.** Her own work is on [ArtMajeur](https://www.artmajeur.com/cennet-busra-gultekin-yildirim).

## How it is made

Unity 6 (URP) and C#, with everything built by scripts.

- **Ink** (`Assets/Cennet/Scripts`, `Resources/Shaders`): there are no drawn images. Every line, leaf, eye and face is a list of points that a pen could have followed. Each vertex knows when the pen reached it, so every drawing can draw itself. Twelve patterns are written as functions in a shader. What you draw grows its own garden, and the game keeps every stroke for the last page.
- **The real world** (`art/`, Blender 5.3 without a window): the room and the courtyard are modelled in Python, and their light is path-traced once for a night and once for a morning, then stored in textures. Cennet is a MakeHuman body with her own face shape, strand hair, dress and jewellery. She has no recorded animation: breathing, walking, drawing and looking up are all computed while you play.
- **Sound** (`tools/music.py`): all music is synthesised with NumPy. One theme in D minor returns in every chapter and reaches D major on the last page. The pen plays notes from the same scale.

Open the folder with Unity 6000.7.1f1, then use the menu **Cennet > Prepare project** and **Cennet > Build for the web** or **Build for Mac**. **Build for phones (web)** makes the same game with smaller textures in a format phones can read; its `Phone.data.unityweb` goes next to the files of the web build, and the page picks the right one. Each script in `art/` and `tools/` says at the top how to run it.

## Credits

| | |
|---|---|
| Body, face shapes and skin | [MakeHuman](http://www.makehumancommunity.org) through [MPFB](https://static.makehumancommunity.org/mpfb.html), CC0 |
| Table, lamp, books, tea set, plants, tree, stone, wood and plaster, night and morning skies | [Poly Haven](https://polyhaven.com), CC0 |
| Font | [Cormorant](https://github.com/CatharsisFonts/Cormorant) by Christian Thalmann, SIL Open Font License |
| Text rendering | TextMesh Pro, part of Unity |
