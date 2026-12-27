import { readdirSync } from 'node:fs';
import { join } from 'node:path';
import { PROJECT_ROOT, type SpriteSpec } from '../lib';
import { bosses } from './bosses';
import { enemies } from './enemies';
import { icons } from './icons';
import { pickups } from './pickups';
import { projectiles } from './projectiles';
import { props } from './props';
import { town } from './town';
import { items } from './items';
import { animeCharacters, portraits } from './anime';
import { endgame } from './endgame';
import { realms } from './realms';
import { tiles } from './tiles';
import { cursors } from './cursors';
import { mapIcons } from './mapicons';

export const all: SpriteSpec[] = [...animeCharacters, ...portraits, ...enemies, ...bosses, ...projectiles, ...pickups, ...icons, ...props, ...endgame, ...realms, ...tiles, ...town, ...items, ...cursors, ...mapIcons];

/** Sprites now sculpted by tools/art/sculpt (one module per figure): the build and the voxel export
 * leave them alone. Their old drawings stay in `all` only for the launcher's cover (launcher.ts). */
const sculpted = new Set(readdirSync(join(PROJECT_ROOT, 'tools/art/sculpt/figures')).map((f) => f.replace(/\.py$/, '')));
export const built = all.filter((s) => !(s.dir.startsWith('assets/sprites/') && sculpted.has(s.name)));
