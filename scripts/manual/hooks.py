"""MkDocs hooks for the YWC manual.

Pictures live in pictures/ at the top of the repo, because the README, the
release notes and the website use them too. This adds the ones the manual's
pages refer to, so the built manual carries its own copies and works offline,
without a second copy of the pictures in the repo.
"""
import os
import re
from urllib.parse import unquote

from mkdocs.structure.files import File

_REF = re.compile(r"""(?:\]\(|src=")(?:\.\./)*pictures/([^)"#?\s]+)""")


def on_files(files, config):
    repo = os.path.dirname(os.path.abspath(config["config_file_path"]))
    wanted = set()
    for f in files.documentation_pages():
        with open(f.abs_src_path, encoding="utf-8") as fh:
            wanted.update(unquote(n) for n in _REF.findall(fh.read()))
    for name in sorted(wanted):
        src = os.path.join(repo, "pictures", name)
        if os.path.isfile(src):
            files.append(File(f"pictures/{name}", repo, config["site_dir"], config["use_directory_urls"]))
    files.append(File.generated(config, "assets/favicon.ico",
                                abs_src_path=os.path.join(repo, "wwwroot", "favicon.ico")))
    return files
