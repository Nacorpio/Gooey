# 07: HDR and 10-bit tone mapping

Status: ready-for-agent
Type: task
Blocked by: 03

**What to build:** HDR and 10-bit video tone-mapped to SDR in the shader, so phone videos look right on Gooey's SDR swap chain.

- [ ] 10-bit and HDR (PQ and HLG) frames are tone-mapped to SDR when drawn, with no extra copy.
- [ ] SDR video is drawn unchanged.
- [ ] Golden images on the reference machine cover an HDR, a 10-bit SDR and an 8-bit SDR clip.
