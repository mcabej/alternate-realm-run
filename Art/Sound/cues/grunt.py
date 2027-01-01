"""A hoarse man under a hood. About half of them make a sound when they fall, or a good chain would be a choir."""
from studio import *

takes(
    'Low hoarse man dying, short breathy groan cut off, realistic, dry, close-mic, no words',
    'Low hoarse man attacking, one short aggressive effort grunt, realistic, dry, no words',
    'Hooded man cut down mid-breath, one short low choked exhale, realistic, restrained, dry, no words, no scream',
    begins=0.12,
    gruntatk_a='DZm5YV6xRrPRV4k7BFDV', gruntdie_a='noWqmQIeqGXoNgCe5cV2', gruntdie_b='8bQHmPYeFBAHN2NuIOBf',
    gruntdie_c='44WaEQ8F6EhsABv6zM6P', gruntdie_e='wbvrPOQ0j0XSxRW5GNT4',
)

@sound('grunt_die', 5, -23)      # a hooded cultist: a hoarse breath
def _(i, r): return fade(pitch(raw(pick(['gruntdie_a', 'gruntdie_c', 'gruntdie_e', 'gruntatk_a', 'gruntdie_b'], i)), near(r, 1.2) - 0.5), 0.3, 0.09)
@sound('grunt_effort', 3, -25)
def _(i, r): return fade(pitch(raw('gruntatk_a'), pick([0, 1.5, -1.5], i)), 0.16, 0.06)
