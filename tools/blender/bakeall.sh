set -e
cd /tmp/bk
for v in peddler:out wraith:outB bot:outC; do
  n=${v%%:*}; d=${v##*:}
  VARIANT=$n /tmp/bpyenv/bin/python model.py -- /tmp/bk/$d 2>&1 | grep -E "parts|rror"
  VARIANT=$n /tmp/bpyenv/bin/python bake.py -- $d/figure.blend $d 1024 2>&1 | grep -E "nodes|rror"
  mkdir -p /tmp/assets_$n; cp $d/vendor_mesh.bin.gz $d/vendor_atlas.bin.gz /tmp/assets_$n/
  echo "done $n"
done
