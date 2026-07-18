# Global Mars data used by T.E.R.R.A.

The globe uses two public-domain scientific products at presentation-friendly sizes.

- `mars_mola_topography_4ppd_int16_msb.bin` is the complete 4-pixel-per-degree
  MGS MOLA MEGDR topography grid (`MEGT90N000CB.IMG`) from NASA's Planetary Data
  System. It is a 1440 x 720, signed 16-bit, big-endian grid in metres, ordered
  from 90 N to 90 S and 0 E to 360 E.
- `mars_viking_global_4096x2048.jpg` is a downsampled copy of the USGS/NASA Ames
  Viking MDIM 2.1 colourized global mosaic. The official 1 km ancillary JPEG was
  reduced to 4096 x 2048 for smooth use on a laptop.

Sources:

- https://pds-geosciences.wustl.edu/missions/mgs/megdr.html
- https://astrogeology.usgs.gov/search/map/mars_viking_colorized_global_mosaic_232m

The globe defaults to 5x elevation exaggeration so global relief is visible from
orbit. Press X to switch to true 1x scale. The separate Jezero HiRISE surface is
not vertically exaggerated.
