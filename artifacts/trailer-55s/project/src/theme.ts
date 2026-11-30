import {Easing, interpolate} from 'remotion';
import brand from '../public/screens/brand.json';

export const T = {
  fps:30, total:1650, bg:brand.bg, deep:'#111214', surface:brand.surface, raised:brand.raised,
  text:brand.text, muted:brand.muted, accent:brand.accent, green:brand.green, border:brand.border,
  font:'"Segoe UI Variable Text", "Segoe UI", sans-serif',
  camera:Easing.bezier(0.2,0,0.25,1), fly:Easing.bezier(0.55,0,0.18,1),
  out:(p:number)=>1-Math.pow(1-p,5), smooth:(p:number)=>p*p*(3-2*p),
};
export const ramp=(frame:number,start:number,duration:number,ease=T.out)=>interpolate(frame,[start,start+duration],[0,1],{extrapolateLeft:'clamp',extrapolateRight:'clamp',easing:ease});
export const mix=(a:number,b:number,p:number)=>a+(b-a)*p;
export const beatF=(n:number)=>Math.round(n*15);
