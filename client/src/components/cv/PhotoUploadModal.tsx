import { Camera, FolderOpen, Save, Trash2, X } from 'lucide-react';
import { useRef, useState } from 'react';
import { Button, Card } from '../ui/UiPrimitives';

interface Props {
  currentPhotoUrl?: string | null;
  fullName: string;
  isSignedIn: boolean;
  saving?: boolean;
  onSave: (photoUrl: string | null) => Promise<void>;
  onClose: () => void;
}

export function PhotoUploadModal({
  currentPhotoUrl,
  fullName,
  isSignedIn,
  saving,
  onSave,
  onClose,
}: Props) {
  const [previewUrl, setPreviewUrl] = useState<string | null>(currentPhotoUrl ?? null);
  const [selectedFileName, setSelectedFileName] = useState<string | null>(null);
  const [error, setError] = useState<string | null>(null);
  const fileInputRef = useRef<HTMLInputElement | null>(null);

  const handleFileChange = (e: React.ChangeEvent<HTMLInputElement>) => {
    const file = e.target.files?.[0];
    e.target.value = '';
    if (!file) return;

    if (!file.type.startsWith('image/')) {
      setError('Please select a valid image file (JPG, PNG, or WebP).');
      return;
    }

    setError(null);
    setSelectedFileName(file.name);

    const reader = new FileReader();
    reader.onload = () => {
      const img = new Image();
      img.onload = () => {
        const size = 400;
        const canvas = document.createElement('canvas');
        canvas.width = size;
        canvas.height = size;
        const ctx = canvas.getContext('2d');
        if (!ctx) return;

        const minSide = Math.min(img.width, img.height);
        const sx = (img.width - minSide) / 2;
        const sy = (img.height - minSide) / 2;
        ctx.drawImage(img, sx, sy, minSide, minSide, 0, 0, size, size);

        setPreviewUrl(canvas.toDataURL('image/jpeg', 0.88));
      };
      img.onerror = () => setError('Could not read the selected image file.');
      img.src = String(reader.result);
    };
    reader.readAsDataURL(file);
  };

  return (
    <div className="fixed inset-0 z-50 flex items-center justify-center bg-slate-950/60 p-4 backdrop-blur-xs">
      <Card className="w-full max-w-sm p-6 space-y-5 relative">
        <button
          type="button"
          onClick={onClose}
          className="absolute right-4 top-4 rounded-lg p-1 text-[var(--ic-muted)] hover:bg-[var(--ic-surface-alt)] cursor-pointer"
          aria-label="Close"
        >
          <X className="h-5 w-5" />
        </button>

        <div>
          <h2 className="text-lg font-bold">Update CV Picture</h2>
          <p className="text-xs text-[var(--ic-muted)] mt-0.5">
            Choose a picture from your computer and save it to your CV.
          </p>
        </div>

        <div className="flex flex-col items-center gap-3 py-2">
          <div className="h-32 w-32 rounded-full overflow-hidden border-4 border-[var(--ic-border)] bg-[var(--ic-surface-alt)] flex items-center justify-center shadow-sm">
            {previewUrl ? (
              <img
                src={previewUrl}
                alt={fullName || 'CV photo preview'}
                referrerPolicy="no-referrer"
                className="h-full w-full object-cover"
              />
            ) : (
              <Camera className="h-10 w-10 text-[var(--ic-muted)]" />
            )}
          </div>

          <input
            ref={fileInputRef}
            type="file"
            accept="image/png,image/jpeg,image/webp,image/gif,image/*"
            onChange={handleFileChange}
            className="hidden"
          />

          <div className="flex items-center justify-center gap-2">
            <Button
              type="button"
              variant="primary"
              size="sm"
              onClick={() => fileInputRef.current?.click()}
            >
              <FolderOpen className="h-4 w-4" /> Browse...
            </Button>
            {previewUrl && (
              <Button
                type="button"
                variant="secondary"
                size="sm"
                onClick={() => {
                  setPreviewUrl(null);
                  setSelectedFileName(null);
                }}
              >
                <Trash2 className="h-3.5 w-3.5 text-rose-600" /> Remove
              </Button>
            )}
          </div>

          {selectedFileName && (
            <p className="text-xs text-emerald-700 font-medium">{selectedFileName}</p>
          )}
        </div>

        {error && <p className="text-xs font-medium text-rose-600 text-center">{error}</p>}

        {!isSignedIn && (
          <p className="rounded-lg bg-[var(--ic-panel)] border border-[var(--ic-border)] px-3 py-2 text-[11px] text-[var(--ic-muted)]">
            Sign in so your uploaded picture is saved permanently to the database.
          </p>
        )}

        <div className="flex items-center justify-end gap-2 pt-2 border-t border-[var(--ic-border)]">
          <Button type="button" variant="secondary" onClick={onClose} disabled={saving}>
            Cancel
          </Button>
          <Button type="button" onClick={() => onSave(previewUrl)} disabled={saving}>
            <Save className="h-4 w-4" />
            {saving ? 'Saving...' : isSignedIn ? 'Save Picture' : 'Apply Picture'}
          </Button>
        </div>
      </Card>
    </div>
  );
}
