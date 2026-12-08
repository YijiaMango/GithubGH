import * as THREE from 'https://cdn.jsdelivr.net/npm/three@0.160.0/build/three.module.js';
import { OrbitControls } from 'https://cdn.jsdelivr.net/npm/three@0.160.0/examples/jsm/controls/OrbitControls.js';

let renderer, scene, camera, controls, mesh, animId;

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

  const grid = new THREE.GridHelper(8, 16, 0x5a4a32, 0x2a241c);
  scene.add(grid);

  controls = new OrbitControls(camera, canvas);
  controls.enableDamping = true;

  const box = new THREE.Mesh(
    new THREE.BoxGeometry(1, 1, 1),
    new THREE.MeshStandardMaterial({ color: 0xd4a14a, metalness: 0.15, roughness: 0.55 })
  );
  mesh = box;
  scene.add(mesh);

  resize();
  loop();
  window.addEventListener('resize', resize);
}

export function setMesh(positions, indices, normals) {
  if (!scene) return;
  if (mesh) {
    scene.remove(mesh);
    mesh.geometry.dispose();
    if (mesh.material) mesh.material.dispose();
  }

  const geo = new THREE.BufferGeometry();
  geo.setAttribute('position', new THREE.Float32BufferAttribute(positions, 3));
  if (indices && indices.length) geo.setIndex(Array.from(indices));
  if (normals && normals.length) {
    geo.setAttribute('normal', new THREE.Float32BufferAttribute(normals, 3));
  } else {
    geo.computeVertexNormals();
  }
  geo.computeBoundingSphere();

  mesh = new THREE.Mesh(
    geo,
    new THREE.MeshStandardMaterial({
      color: 0xe8c078,
      metalness: 0.12,
      roughness: 0.5,
      flatShading: true,
      side: THREE.DoubleSide
    })
  );
  scene.add(mesh);

  const r = geo.boundingSphere?.radius || 1;
  camera.position.set(r * 2.2, r * 1.4, r * 2.4);
  controls.target.set(0, 0, 0);
  controls.update();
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
  if (mesh) {
    mesh.geometry.dispose();
    mesh.material.dispose();
  }
  if (renderer) renderer.dispose();
  renderer = scene = camera = controls = mesh = null;
}

function loop() {
  animId = requestAnimationFrame(loop);
  if (controls) controls.update();
  if (renderer && scene && camera) renderer.render(scene, camera);
}
