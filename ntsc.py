def clock(text):
    return text
def timer(text):
    assert "564480u" in text
    return text
def edit(path,fn):
    data=path.read_bytes()
    changed=fn(data.decode('latin1')).encode('latin1')
    if data!=changed: path.write_bytes(changed)
