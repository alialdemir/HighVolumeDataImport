/** Structural shape accepted by UploadDropZone; the app's UploadFile satisfies it. */
export interface DroppedFile {
  name: string
  size: number
  type?: string
  /** Web File instances are passed directly; native picks use a content URI. */
  file?: File
  uri?: string
}
