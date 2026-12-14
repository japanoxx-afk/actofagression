"""Eugen TRAD (.dic) localisation table: 'TRAD', u32 count, count*(u64 hash,u32 offset,u32 chars), utf-16le pool."""
import struct
def load(b):
    if b[:4]!=b'TRAD': raise ValueError(b[:8])
    n=struct.unpack_from('<I',b,4)[0]; out={}
    for i in range(n):
        h,o,l=struct.unpack_from('<QII',b,8+16*i); out[h]=b[o:o+2*l].decode('utf-16le','replace')
    return out
