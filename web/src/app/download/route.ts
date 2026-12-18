// Short link for the student's laptop: the latest Windows installer on GitHub Releases.
const INSTALLER = "https://github.com/shauryaaojha/icse-companion/releases/latest/download/Abhyas-setup.exe";

export function GET() {
  return Response.redirect(INSTALLER, 302);
}
