"""What build.py builds: one Asset per sprite, declared in the modules of figures/ as `ASSETS`."""
from __future__ import annotations

from dataclasses import dataclass, field
from pathlib import Path
from typing import Callable, Optional

FACING = (("", 0), ("_side", 90), ("_up", 180))  # a figure's three views (left mirrors right)
FRONT = (("", 0),)


@dataclass
class Asset:
    """`frame(anim, i, yaw)` returns (parts, stamps) for one frame; `draw(anim, i, yaw)` returns its RGBA pixels instead."""
    name: str
    dir: str  # under assets/
    size: tuple[int, int]
    frame: Optional[Callable] = None
    draw: Optional[Callable] = None
    anims: list = field(default_factory=lambda: [("default", 1, 10.0)])  # (name, frames, frames per second[, loops])
    views: tuple = FRONT
    foot: float = 3
    zoom: float = 1.0
    pitch: float = 18
    outline: bool = True
    frames: bool = True  # also write the .tres and .tscn (animations); False: only the .png
    voxels: Optional[int] = None  # also a voxel model, this many voxels deep (props, projectiles)
    lies: bool = False  # the voxel model turns around its middle instead of standing on its feet
    edges: bool = False  # may touch the frame's edges (portraits, tiles)
    tiles: bool = False  # a tileset: its .tres is a TileSet of 32x32 tiles, and `wall` gives the 3D wall
    wall: Optional[Callable] = None
    source: Optional[Path] = None  # the painted picture it is made from (portraits, skill icons)

    @property
    def path(self) -> str:
        return f"{self.dir}/{self.name}"
