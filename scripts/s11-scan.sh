#!/usr/bin/env bash
# S11: supply-chain evidence for CampusPass.
set -Eeuo pipefail

root="$(cd "$(dirname "${BASH_SOURCE[0]}")/.." && pwd)"
cd "$root"

output_dir="${S11_OUTPUT_DIR:-Evidence/s11}"
image_tag="${S11_IMAGE_TAG:-campuspass:s11}"
syft_image="anchore/syft@sha256:e97e20b6e6d1699c60296b66ab337941724f9bd06ac279d893eda89601fc4b2a"
trivy_image="aquasec/trivy@sha256:8f6bb947dbc528902e11f2f5be52f7b519f6a39d5d148f41166f2040499768fb"

mkdir -p "$output_dir"

for evidence_file in campuspass-image.tar campuspass.sbom.cdx.json dependencies.json image.json; do
  if [ -e "$output_dir/$evidence_file" ]; then
    echo "Refusing to overwrite existing evidence: $output_dir/$evidence_file. Choose a new S11_OUTPUT_DIR." >&2
    exit 2
  fi
done

docker build --pull --tag "$image_tag" .
docker image inspect "$image_tag" --format '{{index .RepoDigests 0}}' > "$output_dir/image-digest.txt" || true
docker save "$image_tag" --output "$output_dir/campuspass-image.tar"

docker run --rm \
  --volume "$root/$output_dir:/output" \
  "$syft_image" \
  "docker-archive:/output/campuspass-image.tar" \
  --output cyclonedx-json=/output/campuspass.sbom.cdx.json

scan() {
  local name="$1"
  shift

  set +e
  docker run --rm \
    --volume "$root:/source:ro" \
    --volume "$root/$output_dir:/output" \
    "$trivy_image" "$@"
  local result=$?
  set -e

  if [ "$result" -ne 0 ]; then
    echo "S11 $name scan found unfixed HIGH or CRITICAL vulnerabilities. See $output_dir/$name.json." >&2
    exit "$result"
  fi
}

scan dependencies \
  filesystem --scanners vuln --ignore-unfixed --severity HIGH,CRITICAL --exit-code 1 \
  --format json --output /output/dependencies.json /source

scan image \
  image --input /output/campuspass-image.tar --scanners vuln --ignore-unfixed \
  --severity HIGH,CRITICAL --exit-code 1 --format json --output /output/image.json

test -s "$output_dir/campuspass.sbom.cdx.json"
rm -f "$output_dir/campuspass-image.tar"
echo "S11 completed. Evidence: $output_dir"
