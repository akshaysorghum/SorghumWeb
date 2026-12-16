"use client";

import { useEffect, useRef, useState } from "react";
import { adminRequest, assetUrl } from "@/lib/api";

export default function ImageUpload({ value, onUploaded, onRemoved }: { value: string; onUploaded: (url: string) => void; onRemoved: () => void }) {
  const [preview, setPreview] = useState(value);
  const [selectedFile, setSelectedFile] = useState<File>();
  const [busy, setBusy] = useState(false);
  const [error, setError] = useState("");
  const inputRef = useRef<HTMLInputElement>(null);
  useEffect(() => { setPreview(value); }, [value]);
  useEffect(() => () => { if (preview.startsWith("blob:")) URL.revokeObjectURL(preview); }, [preview]);
  function choose(file?: File) {
    if (!file) return;
    setError("");
    if (!["image/jpeg", "image/png", "image/webp"].includes(file.type) || file.size > 5 * 1024 * 1024) {
      setSelectedFile(undefined); setError("Choose a JPG, PNG or WebP image smaller than 5 MB."); return;
    }
    setSelectedFile(file); setPreview(URL.createObjectURL(file));
  }
  async function upload() {
    if (!selectedFile) return;
    setError(""); setBusy(true);
    try {
      const body = new FormData(); body.append("file", selectedFile);
      const result = await adminRequest<{ url: string }>("/api/admin/uploads", { method: "POST", body });
      setSelectedFile(undefined);
      onUploaded(result.url);
    } catch (reason) { setError(reason instanceof Error ? reason.message : "The image could not be uploaded."); }
    finally { setBusy(false); }
  }
  function remove() {
    setError("");
    setSelectedFile(undefined);
    setPreview("");
    if (inputRef.current) inputRef.current.value = "";
    onRemoved();
  }
  return <div className="grid gap-3">
    <p className="text-sm text-[#667168]">Choose a JPG, PNG or WebP image, up to 5 MB. It is resized and compressed automatically.</p>
    {preview && <img className="max-h-48 w-fit max-w-full rounded-xl object-contain" src={preview.startsWith("blob:") ? preview : assetUrl(preview)} alt="Preview of selected image" />}
    <input ref={inputRef} type="file" accept="image/jpeg,image/png,image/webp" onChange={event => { choose(event.target.files?.[0]); event.currentTarget.value = ""; }} />
    {selectedFile && <button className="btn w-fit" type="button" disabled={busy} onClick={() => void upload()}>{busy ? "Uploading…" : "Upload this image"}</button>}
    {preview && <button className="w-fit text-sm text-red-700" type="button" disabled={busy} onClick={remove}>Remove image</button>}
    {busy && <p className="text-sm">Uploading image…</p>}{error && <p className="text-sm text-red-700" role="alert">{error}</p>}
  </div>;
}
