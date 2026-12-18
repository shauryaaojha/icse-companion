import type { Metadata, Viewport } from "next";
import { Fraunces, Hanken_Grotesk, Tiro_Devanagari_Sanskrit } from "next/font/google";
import "./globals.css";

const display = Fraunces({ variable: "--font-display", subsets: ["latin"], axes: ["opsz", "SOFT"] });
const ui = Hanken_Grotesk({ variable: "--font-ui", subsets: ["latin"] });
const deva = Tiro_Devanagari_Sanskrit({ variable: "--font-deva", subsets: ["devanagari", "latin"], weight: "400", style: ["normal", "italic"] });

export const metadata: Metadata = {
  title: { default: "Abhyās", template: "%s · Abhyās" },
  description: "ICSE Class X study companion: sessions, breaks, notebooks and progress.",
  manifest: "/manifest.webmanifest",
  icons: { icon: "/icon.svg" },
};

export const viewport: Viewport = {
  themeColor: [
    { media: "(prefers-color-scheme: light)", color: "#f3ede2" },
    { media: "(prefers-color-scheme: dark)", color: "#12110f" },
  ],
};

export default function RootLayout({ children }: LayoutProps<"/">) {
  return (
    <html lang="en" className={`${display.variable} ${ui.variable} ${deva.variable} h-full`}>
      <body className="min-h-full">{children}</body>
    </html>
  );
}
