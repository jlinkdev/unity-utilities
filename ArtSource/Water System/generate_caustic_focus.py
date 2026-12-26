"""Regenerate WaterCausticFocus.png with Python, NumPy, and Pillow."""

from pathlib import Path

import numpy as np
from PIL import Image


def build_focus_texture():
    width, grid_size, resolution = 6.0, 1400, 384
    samples = (np.arange(grid_size, dtype=np.float32) + .5) / grid_size
    u, v = np.meshgrid(samples, samples)
    tau = 2 * np.pi

    # A periodic displacement groups the crossings into ripple trains. Curvature changes across
    # each train, producing finer folds between the broad convergences; all four edges still tile.
    x = u + .026 * np.sin(tau * (u + v) + 1.2) + .014 * np.sin(tau * (2*v - u) + .5)
    z = v + .020 * np.sin(tau * (u - 2*v) + .3) + .012 * np.sin(tau * (2*u + v) + 2.7)
    long_waves = [(2, 1, .048, .82), (1, -3, .040, 2.1), (3, 2, .047, 1.77),
                  (1, 1, .055, 1.57), (1, -1, .04, .33), (2, 6, .014, 4.9),
                  (-2, 5, .023, 3.9), (5, 1, .026, 1.2), (-6, 3, .011, .51)]
    short_waves = [(7, -6, .0078, 2.25), (-9, 4, .0068, 3.3), (5, 8, .0056, .75),
                   (11, 3, .0048, .19), (3, -12, .0039, 5.9), (-10, -7, .0033, 4.6)]

    def surface(wave_set):
        return sum(amplitude * np.sin(tau * (kx*x + kz*z) + phase)
                   for kx, kz, amplitude, phase in wave_set)

    envelope = .87 + .30 * np.cos(tau * (u-v) + .15) + .18 * np.sin(tau * (2*u+v) - .5)
    swell, ripples = envelope * surface(long_waves), surface(short_waves)
    elevation, azimuth = np.radians([49, 23])
    ix, iy, iz = np.cos(elevation)*np.sin(azimuth), -np.sin(elevation), np.cos(elevation)*np.cos(azimuth)
    mean_refracted_y = -np.sqrt(1 - (1-iy**2) / 1.334**2)

    def ray_surface(ripple_amplitude):
        height = swell + ripple_amplitude * ripples
        slope_x = (np.roll(height, -1, axis=1) - np.roll(height, 1, axis=1)) * (grid_size / (2*width))
        slope_z = (np.roll(height, -1, axis=0) - np.roll(height, 1, axis=0)) * (grid_size / (2*width))
        ny = 1 / np.sqrt(1 + slope_x**2 + slope_z**2)
        nx, nz = -slope_x * ny, -slope_z * ny
        return height, nx, ny, nz, nx*ix + ny*iy + nz*iz

    def irradiance(px, pz, weights):
        px, pz = px % resolution, pz % resolution
        col, row = px.astype(int), pz.astype(int)
        fx, fz = px-col, pz-row
        density = np.zeros(resolution*resolution)
        for ox, oz in [(0, 0), (1, 0), (0, 1), (1, 1)]:
            pixel = (row+oz) % resolution*resolution + (col+ox) % resolution
            weight = weights * (fx if ox else 1-fx) * (fz if oz else 1-fz)
            density += np.bincount(pixel.ravel(), weight.ravel(), minlength=density.size)
        return density.reshape(resolution, resolution) * (resolution/grid_size)**2

    def soften(density, passes):
        for _ in range(passes):
            for axis in (0, 1):
                density = .60*density + .20*(np.roll(density, 1, axis) + np.roll(density, -1, axis))
        return density

    def encode(channels):
        return np.rint(np.clip(channels, 0, 16) * (255/16)).astype(np.uint8)[::-1]

    # Normalized long-, middle- and short-wave responses integrate the seven ray bundles.
    # Narrow outer responses keep gold and blue separately resolvable on the shoulders.
    offsets = [-1.0, -.65, -.30, 0, .33, .68, 1.0]
    response = np.array([[.65, .29, .055, .005, 0, 0, 0],
                         [.08, .17, .17, .23, .18, .12, .05],
                         [0, 0, 0, .025, .095, .32, .56]])
    # Weaker short waves leave narrow continuous folds between the converging crests.
    height, nx, ny, nz, incident_dot = ray_surface(.12 + .43 * envelope**2)
    slices = []
    for layer, depth in enumerate([.8, 1.7, 3.2]):
        bands = []
        # Exaggerate the physical spread enough to resolve a colored shoulder at game resolution.
        spread = .19 * (1.65/depth)**.40
        for offset in offsets:
            eta = 1 / (1.334 + spread*offset)
            bend = eta*incident_dot + np.sqrt(1 - eta**2 * (1-incident_dot**2))
            tx, ty, tz = eta*ix - bend*nx, eta*iy - bend*ny, eta*iz - bend*nz
            travel = -(depth+height) / ty
            # Partially center each wavelength on its own flat-water ray. Ripple curvature then
            # controls where the spectral lobes converge or fan apart along an individual fold.
            band_y = -np.sqrt(1 - eta**2 * (1-iy**2))
            projection = .47/(1.334*mean_refracted_y) + .53*eta/band_y
            px = (u + (tx*travel + depth*ix*projection)/width) * resolution
            pz = (v + (tz*travel + depth*iz*projection)/width) * resolution
            core = soften(irradiance(px, pz, 1), layer)
            # Partial angular spread around the solar core produces a dim, wider skirt.
            bands.append(.56*core + .44*soften(core, 10+layer*5))
        rgb = np.stack(bands, axis=2) @ response.T
        slices.append(encode(np.dstack((rgb,bands[3]))))

    # Reflection is achromatic. Four heights in the final slice follow rays reflected upward
    # from the full ripple field, with an angular footprint that grows on distant wall receivers.
    height, nx, ny, nz, incident_dot = ray_surface(.36 + .75 * envelope**2)
    rx, ry, rz = ix-2*incident_dot*nx, iy-2*incident_dot*ny, iz-2*incident_dot*nz
    fresnel = .0204 + .9796*(1-np.clip(-incident_dot,0,1))**5
    weights = np.where(ry>.08, fresnel, 0)
    weights /= weights.mean()
    reflected = []
    for layer, wall_height in enumerate([.50, 1.35, 2.8, 5.2]):
        distance = (wall_height-height) / np.maximum(ry,.08)
        px = (u + (rx*distance - wall_height*ix/(-iy))/width)*resolution
        pz = (v + (rz*distance - wall_height*iz/(-iy))/width)*resolution
        density = irradiance(px,pz,weights)
        reflected.append(soften(density, 3+layer*5))
    slices.append(encode(np.stack(reflected,axis=2)))
    return Image.fromarray(np.concatenate(slices, axis=1))


if __name__ == "__main__":
    package = Path(__file__).resolve().parents[2] / "Packages/com.jlinkdev.water-system"
    build_focus_texture().save(package / "Runtime/Resources/WaterCausticFocus.png", optimize=True)
