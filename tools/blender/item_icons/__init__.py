"""Builders for item icons, one module per kind of thing. ITEMS: id -> dict(make=..., view=..., roll=..., fill=...)."""
import sys

ITEMS = {}


def item(name=None, **kw):
    """Decorator: the function (or the given id) builds the model of an icon."""
    def deco(fn):
        ITEMS[name or fn.__name__] = dict(make=fn, module=sys._getframe(1).f_globals["__name__"].split(".")[-1], **kw)
        return fn
    return deco
