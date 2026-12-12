shader_type canvas_item;
render_mode unshaded;

uniform vec4 glow_color : source_color =
    vec4(1.0, 0.45, 0.02, 1.0);

uniform float glow_strength : hint_range(0.0, 2.0) = 0.8;
uniform float pulse_speed : hint_range(0.0, 5.0) = 1.5;
uniform float pulse_amount : hint_range(0.0, 0.5) = 0.15;

varying vec4 tint;

void vertex() {
    tint = COLOR;

    // Espacio adicional para dibujar el resplandor.
    VERTEX += (UV * 2.0 - 1.0) * 4.0;
}

void fragment() {

    vec2 pixel = TEXTURE_PIXEL_SIZE;

    // Mantener el tamaño original del aro.
    vec2 uv = (UV - 0.5) *
        (vec2(1.0) + 8.0 * pixel) + 0.5;

    vec4 base = vec4(0.0);

    if (uv.x >= 0.0 && uv.x <= 1.0 &&
        uv.y >= 0.0 && uv.y <= 1.0) {
        base = texture(TEXTURE, uv);
    }

    // Pulsacion luminosa.
    float pulse = 1.0 + sin(TIME * pulse_speed)
        * pulse_amount;

    // Calcular el halo alrededor del aro.
    float glow = 0.0;
    float total_weight = 0.0;

    for (int x = -2; x <= 2; x++) {
        for (int y = -2; y <= 2; y++) {

            vec2 offset = vec2(float(x), float(y));

            float weight = exp(
                -dot(offset, offset) / 4.0
            );

            vec2 sample_uv = uv + offset * pixel * 1.5;

            if (sample_uv.x >= 0.0 &&
                sample_uv.x <= 1.0 &&
                sample_uv.y >= 0.0 &&
                sample_uv.y <= 1.0) {

                glow += texture(
                    TEXTURE, sample_uv
                ).a * weight;
            }

            total_weight += weight;
        }
    }

    glow /= total_weight;

    float halo_alpha = clamp(
        glow * glow_strength * pulse,
        0.0, 1.0
    );

    vec3 ring_color = clamp(
        base.rgb * pulse, 0.0, 1.0
    );

    float halo_weight = halo_alpha * (1.0 - base.a);
    float alpha = base.a + halo_weight;

    vec3 final_color = (
        ring_color * base.a +
        glow_color.rgb * halo_weight
    ) / max(alpha, 0.0001);

    COLOR = vec4(final_color, alpha) * tint;
}
