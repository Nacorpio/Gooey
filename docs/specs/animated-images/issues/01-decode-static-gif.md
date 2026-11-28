# 01: Decode a static GIF into RGBA pixels

Status: ready-for-agent
Type: task
Blocked by: None (can start immediately)

**What to build:** a managed GIF decoder that turns a single-frame GIF into RGBA pixels, written for NativeAOT and with no allocations after setup. It is the first implementation of the replaceable decoder interface that APNG, WebP and AVIF later implement too, so the interface is shaped here around a real caller. GIFs arrive from chats and the web, so the decoder treats every input as untrusted from the start.

- [ ] LZW decoding into pooled buffers, with global and local color tables, transparency and interlacing.
- [ ] The decoder sits behind a public decoder interface that an app can replace, and nothing outside the decoder depends on GIF specifics.
- [ ] Configurable limits on dimensions, total decoded bytes and decode time; header values are never trusted, and a breach fails cleanly with an error, never a crash or hang.
- [ ] Golden-image tests compare decoded pixels with reference output for a set of static GIFs, including interlaced, transparent and local-color-table files.
- [ ] A test shows that decoding again after setup allocates 0 bytes.
- [ ] The decoder builds and runs under NativeAOT without trim or AOT warnings.
