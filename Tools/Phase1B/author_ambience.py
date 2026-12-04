"""Quiet original ambient wind and bird calls for the local courtyard."""
import math
import random
import struct
import wave
from pathlib import Path

time=16
rate=24000
rng=random.Random(811)
count=time*rate
bed=0
samples=bytearray()
chirps=[(1.18,0.22,1700),(1.64,.26,1920),(4.56,.21,1880),
        (6.82,.36,1600),(8.1,.17,2170),(11.61,.26,1820),(13.8,.21,1940)]
for i in range(count):
    moment=i/rate
    fade=min(1,moment/.08,(time-moment)/.08)
    bed=.986*bed+.014*rng.uniform(-1,1)
    value=bed*.033
    for start,length,hz in chirps:
        age=moment-start
        if 0<age<length:
            shape=math.sin(math.pi*age/length)**2
            value+=.021*shape*math.sin(2*math.pi*(hz*age+315*age*age)+1.1*math.sin(123*age))
    samples.extend(struct.pack("<h",int(32767*fade*value)))
path=Path("Assets/GullyVerse/Environment/Phase1B/NeighbourhoodAmbience.wav")
with wave.open(str(path),"wb") as stream:
    stream.setparams((1,2,rate,0,"NONE","not compressed"))
    stream.writeframes(samples)
