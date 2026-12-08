let el, ref, onOver, onLeave, onDrop;

export function bind(elementId, dotnetRef) {
  unbind();
  el = document.getElementById(elementId);
  if (!el) throw new Error('drop target not found: ' + elementId);
  ref = dotnetRef;

  onOver = (e) => {
    e.preventDefault();
    e.stopPropagation();
    if (e.dataTransfer) e.dataTransfer.dropEffect = 'copy';
    ref.invokeMethodAsync('OnViewportDrag', true);
  };
  onLeave = (e) => {
    if (e.relatedTarget && el.contains(e.relatedTarget)) return;
    ref.invokeMethodAsync('OnViewportDrag', false);
  };
  onDrop = async (e) => {
    e.preventDefault();
    e.stopPropagation();
    ref.invokeMethodAsync('OnViewportDrag', false);
    const file = [...(e.dataTransfer?.files || [])].find(f =>
      /\.obj$/i.test(f.name) || f.type.includes('obj') || f.type === 'text/plain'
    ) || e.dataTransfer?.files?.[0];
    if (!file) return;
    const buf = new Uint8Array(await file.arrayBuffer());
    await ref.invokeMethodAsync('OnObjDropped', buf, file.name);
  };

  el.addEventListener('dragenter', onOver);
  el.addEventListener('dragover', onOver);
  el.addEventListener('dragleave', onLeave);
  el.addEventListener('drop', onDrop);
}

export function unbind() {
  if (!el) return;
  el.removeEventListener('dragenter', onOver);
  el.removeEventListener('dragover', onOver);
  el.removeEventListener('dragleave', onLeave);
  el.removeEventListener('drop', onDrop);
  el = ref = onOver = onLeave = onDrop = null;
}
