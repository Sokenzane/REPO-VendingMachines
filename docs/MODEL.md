# CHOMP-O! vending machine

[Coordinates](#coordinates) · [Rig](#rig) · [Stock and delivery](#stock-and-delivery) · [Intake and text](#intake-and-text) · [Streams](#streams) · [Rebuild](#rebuild) · [Checks](#checks)

## Coordinates

Metres, origin at the floor centre of the cabinet. Blender uses Z up and +Y out of the front. Unity uses Y up and +Z out. A Blender position or normal (x, y, z) becomes (x, z, y). The exporter reverses winding once. Positive rotations about Blender X, Y, Z correspond to negative rotations about Unity X, Z, Y respectively. Seen from the front, +X is on the viewer's left.

The painted shell is 1.00 m wide and roughly 0.80 m deep. Complete rest bounds in Unity are (−0.512, 0, −0.400) to (0.512, 1.901, 0.52691), including side covers and handle. Leave extra space in front for the handle pull. See the [front](preview/front.png), [three-quarter](preview/three-quarter.png), [scale](preview/scale.png) and [flashlight](preview/flashlight.png) views.

## Rig

Parent all 16 machine nodes to one floor root at identity rotation and unit scale. Positions below are root-relative. Mesh vertices are already local to the indicated pivot. The machine totals **12,440 triangles**.

| Node | Blender pivot | Unity pivot | Triangles |
| --- | --- | --- | ---: |
| Body | (0, 0, 0) | (0, 0, 0) | 7,480 |
| Glass | (0, .395, 1.490) | (0, 1.490, .395) | 28 |
| Header | (0, .418, 1.790) | (0, 1.790, .418) | 60 |
| Screen | (−.297, .422, 1.049) | (−.297, 1.049, .422) | 60 |
| Flap | (.157, .370, 1.126) | (.157, 1.126, .370) | 60 |
| Lever | (−.306, .469, .780) | (−.306, .780, .469) | 332 |
| Button0 … Button4 | (x, .444, 1.254) | (x, 1.254, .444) | 60 each |
| Coil0 … Coil4 | (x, −.115, 1.407) | (x, 1.407, −.115) | 824 each |

| Index from left | Button legend | x for button, coil and stock |
| ---: | ---: | ---: |
| 0 | 1 | +.344 |
| 1 | 2 | +.172 |
| 2 | 3 | 0 |
| 3 | 4 | −.172 |
| 4 | 5 | −.344 |

- Swing the intake flap inward about its top edge by **−82° Blender X / +82° Unity X**. Close it before vending. Its swing uses the same interior space as the falling stock.
- Pull the lever out toward the player by **+30° Blender X / −30° Unity X**, then spring back to zero.
- Advance a coil by **+360° Blender Y / −360° Unity Z**. Interpolate the angle continuously through one turn. Rest and end orientations coincide.
- Press a button 1 mm inward along −Y Blender / −Z Unity. The key face is .103 × .057 m, with front depth .456. Keep the printed number visible when lighting it.

## Stock and delivery

The [eight items](preview/products.png) are independent. Each has a centred bounding box and pivot (0, 0, 0) in both spaces. They face out like the cabinet. Width, depth and height are local extents in metres. Heights include tabs, nozzles, pins and bent paper.

| Node | Width | Depth | Height | Half height | Triangles |
| --- | ---: | ---: | ---: | ---: | ---: |
| Can | .104 | .10242 | .1916 | .0958 | 508 |
| Bar | .098 | .041 | .192 | .096 | 732 |
| Smoke | .123 | .1166 | .1845 | .09225 | 580 |
| Foam | .092 | .0897 | .234 | .117 | 476 |
| Flare | .066 | .06434 | .267 | .1335 | 800 |
| Mystery | .122 | .0202 | .190 | .095 | 92 |
| Change | .122 | .0202 | .190 | .095 | 92 |
| Duck | .138 | .15592 | .153 | .0765 | 732 |

Use half height **h** from the table. Shelf centres are (x, .126, 1.333 + h) in Blender or (x, 1.333 + h, .126) in Unity. Keep the stock upright ahead of the coil pushers. Slide it to depth .260, then drop vertically behind the fascia, keeping x fixed. The centre lane drops onto the tray at (0, .260, .260 + h) in Blender or (0, .260 + h, .260) in Unity. For a release above the floor use .275 + h instead. Place change in a separate clear lane.

Tray rail tops are at height .260, the retaining lip reaches .307 and the back wall ends at depth .1205. The open front spans approximately x ±.412 and heights .307 to .528. Keep the bin accessible for grabbing. There is no tray flap. The [three-quarter view](preview/three-quarter.png) shows an empty lane, a can and a coupon in the tray.

## Intake and text

- The [intake](preview/intake.png) is centred at x .157, height 1.026. The inner rim measures .491 × .210 m before teeth and corner radii. A clear .460 × .120 m box in front of the flap runs from depth .380 to .520. Its Blender centre and size are (.157, .450, 1.026) and (.460, .140, .120). Unity equivalents are (.157, 1.026, .450) and (.460, .120, .140). Shrink large props before passing the teeth.
- Screen face depth is .425. Use a .206 × .136 m text rectangle centred at (−.297, .427, 1.049) in Blender or (−.297, 1.049, .427) in Unity. This is .005 forward of the Screen pivot. Allow wrapping.
- The Change coupon has a flat front at local depth .0021. Put the amount within .090 × .040 m centred at (0, .0027, −.005) in Blender or (0, −.005, .0027) in Unity, relative to the coupon. Use dark ink. Both text rectangles face outward with visual right along −X.
- Use low-opacity transparent Glass. Header and Screen have neutral artwork for independent emission. Preserve the atlas under the light tint. The [English warning](preview/sticker.png), intake legend and button numbers are part of the artwork.

## Streams

Decompress each file in `assets`. The two independent pairs use the same schema as SafeCracking and MonsterBait.

| Prefix | Mesh | Atlas |
| --- | --- | --- |
| machine | `machine_mesh.bin.gz`, 16 nodes | `machine_atlas.bin.gz`, 1024² |
| items | `items_mesh.bin.gz`, 8 nodes, 4,012 triangles total | `items_atlas.bin.gz`, 512² |

- BMV1 begins with four ASCII magic bytes and a little-endian Int32 node count. Each node stores Int32 UTF-8 byte length, name bytes, Int32 vertex and index counts, then vertex and index arrays. Each vertex contains eight Float32 values in Unity position XYZ, normal XYZ, UV order. Read Int32 indices in triples. Preserve split normals and UV seams. The stream omits pivots.
- BMA1 begins with four ASCII magic bytes and a little-endian Int32 side length, followed by bottom-up RGB24 sRGB pixels. Use clamp and bilinear or trilinear filtering. Artwork has five pixels of padding on the machine and three on items. Per-corner rays select baked contact shadows on the shared colour ramps. Moving nodes and items are sampled independently.

## Rebuild

Run from the VendingMachines folder in PowerShell with Python 3.13, bpy 5.3.1, NumPy, Pillow and Windows Impact, Arial Bold, Segoe UI Black Italic and Consolas Bold. Pillow can come from the base Python installation. The icon step uses the shared `_brand/render3d.py` one folder above this project.

```powershell
$py = 'E:\Projects\_Tools\blender-venv\Scripts\python.exe'
New-Item -ItemType Directory -Force _tmp | Out-Null
$prior = $env:TEMP, $env:TMP, $env:BLENDER_USER_RESOURCES
Push-Location _tmp
try {
    $env:TEMP = $env:TMP = $PWD.Path
    $env:BLENDER_USER_RESOURCES = Join-Path $PWD 'blender-vend'
    foreach ($step in 'bake', 'verify', 'render', 'icon') {
        & $py -B "../tools/blender/$step.py"
        if ($LASTEXITCODE) { throw "$step failed" }
    }
} finally {
    $env:TEMP, $env:TMP, $env:BLENDER_USER_RESOURCES = $prior
    Pop-Location
}
```

[Model](../tools/blender/model.py) and [paint](../tools/blender/paint.py) supply the geometry and atlas to [bake](../tools/blender/bake.py). For quick checks pass `--draft --only front intake` to [render](../tools/blender/render.py). Drafts go to `_tmp`. The [icon step](../tools/blender/icon.py) writes the [raw 512 render](icon/icon-512-raw.png) and the [stamped 256 icon](../icon.png).

## Checks

[verify.py](../tools/blender/verify.py) opens all four compressed files and checks headers, lengths, node order, counts, winding, normals, indices, UVs, item centring, floor contact, grayscale light panels and blank amount area. It checks cabinet clearance at 1° steps for the flap and lever, 5° for each coil and .25 mm for each button. It tests the swept boxes of all eight upright items through the slide and fall in each of five lanes with the flap closed.

The previews use decoded meshes and atlas pixels in Cycles. The lamps, corridor, silhouette and example placement of the delivered items are staging. The screen and coupon are intentionally blank for runtime text. Unity lighting, colliders, dynamic tumbling and in-game readability require a game test.
