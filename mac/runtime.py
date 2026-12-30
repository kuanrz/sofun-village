import pathlib, hashlib, urllib.request, concurrent.futures, zipfile
root=pathlib.Path('build')
digests={'darwin-arm64':'84f1ec67f762bcdefc201c230cbbf289259e9e095ff7327094f6a3c9776a9cb2','darwin-x64':'f95e531c5e2c6ecc4f867b9b8f3e5d636115e4f4cd55b34acc74ff43e6119a5b','win32-x64':'ecd177071a451c969516cc945187ea1c9dcd5c95804c852081e8d36a994c7600'}
def runtime(platform):
    root.mkdir(exist_ok=True)
    name=f'electron-v45.8.3-{platform}.zip'
    path=root/name
    if not path.exists(): urllib.request.urlretrieve('https://github.com/electron/electron/releases/download/v45.8.3/'+name,path)
    if hashlib.sha256(path.read_bytes()).hexdigest()!=digests[platform]: raise ValueError(name)
    return path
if __name__=='__main__':
    with concurrent.futures.ThreadPoolExecutor(3) as pool: print(list(pool.map(runtime,digests)))
    zipfile.ZipFile(runtime('win32-x64')).extractall(root/'electron')
