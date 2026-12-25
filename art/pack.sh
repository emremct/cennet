#!/bin/zsh
# pack.sh <figure export> <hair export> <world export> <poly haven folder> <drawings atlas>: gathers everything the 3D world needs into Resources/Real
F=$1; H=$2; W=$3; PH=$4; INK=$5; R=${0:a:h}/../Assets/Cennet/Resources/Real; mkdir -p $R/Tex
cp $F/cennet.bytes $H/hair_pink.bytes $W/world.bytes $R/; cp $W/lm_*.jpg $F/skin.jpg $R/Tex/; cp $INK $R/Tex/pages.jpg; cp $F/hair_atlas.png $F/dress.png $F/eye.png $F/lash.png $R/Tex/
ff(){ ffmpeg -v error -y "$@" </dev/null; }
# a few EXR files use a compression ffmpeg cannot read: those get an even, slightly rough surface
ok(){ ! ffmpeg -v error -i $1 -f null - </dev/null 2>&1 | grep -q failed; }
for t in old_stone_wall white_plaster_02 large_floor_tiles_02 oak_wood_planks sandstone_blocks_05; do for k in diff nor rough; do ff -i $PH/t/${t}_$k.jpg -vf scale=1024:1024 -q:v 3 $R/Tex/${t}_$k.jpg; done; done
typeset -A D A
while IFS=$'\t' read -r m n p; do
  case $n in *mask*|*glass*|*metal*) continue;; jacaranda_tree_branches*) [[ $m == jacaranda_tree_trunk ]] && continue;; esac
  s=1024; [[ $m == (desk_lamp_arm_01|planter_pot_clay|antique_ceramic_vase_01|wooden_lantern_01|potted_plant_04|jacaranda_tree_trunk|jacaranda_tree_branches|stationery_supplies|book_encyclopedia_set_01_paper) ]] && s=512; [[ $m == desk_lamp_arm_01_light ]] && continue
  case $n in *diff*) D[$m]=$p; ff -i $p -vf "scale=$s:$s,format=rgb24" -q:v 3 $R/Tex/${m}_diff.jpg;; *alpha*) A[$m]=$p;; *nor*) ff -i $p -vf "scale=$s:$s,format=rgb24" -q:v 3 $R/Tex/${m}_nor.jpg;; *rough*) if ok $p; then ff -i $p -vf "scale=$s:$s,format=rgb24" -q:v 3 $R/Tex/${m}_rough.jpg; else ff -f lavfi -i color=c=0x999999:s=8x8 -frames:v 1 $R/Tex/${m}_rough.jpg; fi;; esac
done < $W/textures.txt
for m in ${(k)A}; do ff -i $D[$m] -i $A[$m] -filter_complex "[0]scale=1024:1024,format=rgb24[a];[1]scale=1024:1024,format=gray[b];[a][b]alphamerge" $R/Tex/${m}_diff.png; rm -f $R/Tex/${m}_diff.jpg $R/Tex/${m}_nor.jpg $R/Tex/${m}_rough.jpg; done
du -sh $R; ls $R/Tex | wc -l
