# Rampas maestras: las del Arcanista (extraídas de su hoja) + las que faltan, mismo criterio (sombra fría/rojiza, luz cálida)
def h(s): return tuple(int(s[i:i+2],16) for i in (0,2,4))
R={
 'bone':['3a2a2c','6b564d','9c836b','c9b38f','ead9b6'],
 'iron':['1d1d28','2f3648','525d72','8792a0','c9d2d3'],
 'gold':['45281b','8d683e','b17441','c49459','efd08a'],
 'red': ['2b0d12','49130b','6e261c','8a3324','a84a34'],
 'leather':['1e1111','3a1f16','603725','8d5a38','b98650'],
 'navy':['1d1d28','1f2842','25314e','34466a','50688f'],
 'rust':['2a1a1c','4f3530','7a5a4c','a8968a','dcd6c8'],
 'wood':['251411','45281b','6f4c33','96683f','bb894e'],
 'skin':['6e3f35','ae877a','d4a18f','eac0b1','f3d5c9'],
 'hair':['2b0d12','5a1a14','8f3018','bf5426','e08a45'],
 'void':['130b0d','130b0d','130b0d','1c171c','1c171c'],
 'eye':['2a7f93','4fc3cf','7fe9ea','c8fbf2','ffffff'],
 'ember':['8a2410','d0451a','f58a2a','ffc95a','fff3b8'],
 'stone':['1c171c','393338','57504f','7d746b','a79c8c'],
}
R={k:[h(c) for c in v] for k,v in R.items()}
OUT=h('130b0d')
