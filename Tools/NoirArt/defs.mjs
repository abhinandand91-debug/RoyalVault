// Gradients and filters shared by every Noir Riviera picture (colours from the art direction board)
export const defs = `
<linearGradient id="rose" x1="0" y1="0" x2="0" y2="1"><stop offset="0" stop-color="#FFF0E1"/><stop offset="0.4" stop-color="#E9C9A6"/><stop offset="0.75" stop-color="#B7845B"/><stop offset="1" stop-color="#7A4C2F"/></linearGradient>
<linearGradient id="roseAcross" x1="0" y1="0" x2="1" y2="0"><stop offset="0" stop-color="#7A4C2F"/><stop offset="0.35" stop-color="#FFF0E1"/><stop offset="0.65" stop-color="#E9C9A6"/><stop offset="1" stop-color="#7A4C2F"/></linearGradient>
<radialGradient id="enamelRed" cx="0.4" cy="0.28" r="0.85"><stop offset="0" stop-color="#FF7F8E"/><stop offset="0.45" stop-color="#C2173A"/><stop offset="1" stop-color="#4A0512"/></radialGradient>
<radialGradient id="enamelInk" cx="0.4" cy="0.28" r="0.9"><stop offset="0" stop-color="#8E9BD0"/><stop offset="0.45" stop-color="#2B3770"/><stop offset="1" stop-color="#0A0F26"/></radialGradient>
<linearGradient id="inkFlat" gradientUnits="userSpaceOnUse" x1="30" y1="14" x2="62" y2="90"><stop offset="0" stop-color="#7885BE"/><stop offset="0.45" stop-color="#2B3770"/><stop offset="1" stop-color="#0A0F26"/></linearGradient>
<radialGradient id="wine" cx="0.5" cy="0.3" r="0.9"><stop offset="0" stop-color="#7A1830"/><stop offset="1" stop-color="#2A0611"/></radialGradient>
<radialGradient id="midnight" cx="0.5" cy="0.35" r="0.75"><stop offset="0" stop-color="#2A3568"/><stop offset="1" stop-color="#080B1C"/></radialGradient>
<radialGradient id="walnut" cx="0.45" cy="0.3" r="0.9"><stop offset="0" stop-color="#7A3A1E"/><stop offset="0.6" stop-color="#421A0D"/><stop offset="1" stop-color="#1E0A05"/></radialGradient>
<radialGradient id="champagne" cx="0.5" cy="0.2" r="0.9"><stop offset="0" stop-color="#FFF6C9"/><stop offset="0.6" stop-color="#F1CF6E"/><stop offset="1" stop-color="#B98A2C"/></radialGradient>
<radialGradient id="glass" cx="0.35" cy="0.3" r="0.9"><stop offset="0" stop-color="#FFFFFF" stop-opacity="0.75"/><stop offset="1" stop-color="#BFD3F0" stop-opacity="0.3"/></radialGradient>
<radialGradient id="stone" cx="0.45" cy="0.3" r="0.8"><stop offset="0" stop-color="#FFFFFF"/><stop offset="0.5" stop-color="#DDEBFF"/><stop offset="1" stop-color="#8095B8"/></radialGradient>
<radialGradient id="pearl" cx="0.38" cy="0.32" r="0.8"><stop offset="0" stop-color="#FFFFFF"/><stop offset="0.55" stop-color="#F3E6DC"/><stop offset="1" stop-color="#A98E80"/></radialGradient>
<linearGradient id="ivory" x1="0" y1="0" x2="0" y2="1"><stop offset="0" stop-color="#FFFBF3"/><stop offset="1" stop-color="#E6D6C2"/></linearGradient>
<linearGradient id="gloss" x1="0" y1="0" x2="0" y2="1"><stop offset="0" stop-color="#FFFFFF" stop-opacity="0.95"/><stop offset="1" stop-color="#FFFFFF" stop-opacity="0.05"/></linearGradient>
<linearGradient id="velvet" x1="0" y1="0" x2="0" y2="1"><stop offset="0" stop-color="#5A1024"/><stop offset="0.7" stop-color="#2A0611"/><stop offset="1" stop-color="#1A030A"/></linearGradient>
<radialGradient id="halo"><stop offset="0" stop-color="#FFDFAE" stop-opacity="0.6"/><stop offset="0.35" stop-color="#FFD9A0" stop-opacity="0.2"/><stop offset="1" stop-color="#FFD9A0" stop-opacity="0"/></radialGradient>
<filter id="lift" x="-20%" y="-20%" width="140%" height="150%"><feDropShadow dx="0" dy="1.8" stdDeviation="1.8" flood-color="#000" flood-opacity="0.6"/></filter>
<filter id="relief" x="-10%" y="-10%" width="120%" height="120%" color-interpolation-filters="sRGB">
  <feGaussianBlur in="SourceAlpha" stdDeviation="0.9" result="height"/>
  <feSpecularLighting in="height" surfaceScale="2.4" specularConstant="0.75" specularExponent="22" lighting-color="#FFF4E6" result="light"><feDistantLight azimuth="235" elevation="48"/></feSpecularLighting>
  <feComposite in="light" in2="SourceAlpha" operator="in" result="lit"/>
  <feComposite in="SourceGraphic" in2="lit" operator="arithmetic" k1="0" k2="1" k3="0.85" k4="0"/>
</filter>`;
