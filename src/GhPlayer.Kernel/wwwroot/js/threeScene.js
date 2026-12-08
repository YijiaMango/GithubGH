import * as THREE from 'three';
import { OrbitControls } from 'three/addons/controls/OrbitControls.js';

let renderer, scene, camera, controls, mesh, wire, animId;
let displayMode = 'both'; // solid | wire | both
let lastGeo = null;
let framed = false;

export function init(canvasId) {
  const canvas = document.getElementById(canvasId);
  if (!canvas) throw new Error('canvas not found: ' + canvasId);

  scene = new THREE.Scene();
  scene.background = new THREE.Color(0x12100e);

  camera = new THREE.PerspectiveCamera(42, 1, 0.05, 200);
  camera.position.set(2.2, 1.6, 2.8);

  renderer = new THREE.WebGLRenderer({ canvas, antialias: true });
  renderer.setPixelRatio(Math.min(devicePixelRatio, 2));

  scene.add(new THREE.HemisphereLight(0xf2efe4, 0x3d4a38, 0.55));
  const sun = new THREE.DirectionalLight(0xfff3d8, 1.2);
  sun.position.set(3, 5, 2);
  scene.add(sun);

  controls = new OrbitControls(camera, canvas);
  controls.enableDamping = true;

  const box = new THREE.BoxGeometry(1, 1, 1);
  lastGeo = box;
  rebuildDisplay();

  resize();
  loop();
  window.addEventListener('resize', resize);
}

export function setMesh(positions, indices, normals, keepCamera) {
  if (!scene) return;
  disposeMeshObjects();

  const geo = new THREE.BufferGeometry();
  geo.setAttribute('position', new THREE.Float32BufferAttribute(positions, 3));
  if (indices && indices.length) geo.setIndex(Array.from(indices));
  if (normals && normals.length) {
    geo.setAttribute('normal', new THREE.Float32BufferAttribute(normals, 3));
  } else {
    geo.computeVertexNormals();
  }
  geo.computeBoundingSphere();
  lastGeo = geo;
  rebuildDisplay();

  if (!keepCamera || !framed) {
    const r = geo.boundingSphere?.radius || 1;
    camera.position.set(r * 2.2, r * 1.4, r * 2.4);
    controls.target.set(0, 0, 0);
    controls.update();
    framed = true;
  }
}

export function setDisplayMode(mode) {
  if (mode !== 'solid' && mode !== 'wire' && mode !== 'both') return;
  displayMode = mode;
  rebuildDisplay();
}

function rebuildDisplay() {
  if (!scene || !lastGeo) return;
  disposeMeshObjects(false);

  const showSolid = displayMode === 'solid' || displayMode === 'both';
  const showWire = displayMode === 'wire' || displayMode === 'both';

  if (showSolid) {
    mesh = new THREE.Mesh(
      lastGeo,
      new THREE.MeshStandardMaterial({
        color: 0xe8c078,
        metalness: 0.12,
        roughness: 0.5,
        flatShading: true,
        side: THREE.DoubleSide,
        polygonOffset: true,
        polygonOffsetFactor: 1,
        polygonOffsetUnits: 1
      })
    );
    scene.add(mesh);
  }

  if (showWire) {
    // WireframeGeometry 才看得到細分／減面；EdgesGeometry 會吃掉共面邊
    const edges = new THREE.WireframeGeometry(lastGeo);
    wire = new THREE.LineSegments(
      edges,
      new THREE.LineBasicMaterial({
        color: displayMode === 'wire' ? 0xe8c078 : 0x1a1208,
        transparent: displayMode === 'both',
        opacity: displayMode === 'both' ? 0.9 : 1
      })
    );
    scene.add(wire);
  }
}

function disposeMeshObjects(disposeGeo = true) {
  if (mesh) {
    scene.remove(mesh);
    if (mesh.material) mesh.material.dispose();
    mesh = null;
  }
  if (wire) {
    scene.remove(wire);
    wire.geometry.dispose();
    wire.material.dispose();
    wire = null;
  }
  if (disposeGeo && lastGeo) {
    lastGeo.dispose();
    lastGeo = null;
  }
}

export function resize() {
  if (!renderer || !camera) return;
  const canvas = renderer.domElement;
  const parent = canvas.parentElement || canvas;
  const w = Math.max(1, parent.clientWidth);
  const h = Math.max(1, parent.clientHeight);
  camera.aspect = w / h;
  camera.updateProjectionMatrix();
  renderer.setSize(w, h, false);
}

export function dispose() {
  if (animId) cancelAnimationFrame(animId);
  window.removeEventListener('resize', resize);
  disposeMeshObjects(true);
  if (renderer) renderer.dispose();
  renderer = scene = camera = controls = null;
  framed = false;
}

function loop() {
  animId = requestAnimationFrame(loop);
  if (controls) controls.update();
  if (renderer && scene && camera) renderer.render(scene, camera);
}
