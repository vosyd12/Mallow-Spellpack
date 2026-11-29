import fs from 'node:fs';
import zlib from 'node:zlib';
import crypto from 'node:crypto';
const root='Assets/Resources/PrototypeItems'; fs.mkdirSync(root,{recursive:true});
const crcTable=Array.from({length:256},(_,n)=>{for(let k=0;k<8;k++)n=n&1?0xedb88320^(n>>>1):n>>>1;return n>>>0;});
const crc=b=>{let c=0xffffffff;for(const v of b)c=crcTable[(c^v)&255]^(c>>>8);return(c^0xffffffff)>>>0;};
const chunk=(name,data)=>{let n=Buffer.from(name),l=Buffer.alloc(4),c=Buffer.alloc(4);l.writeUInt32BE(data.length);c.writeUInt32BE(crc(Buffer.concat([n,data])));return Buffer.concat([l,n,data,c]);};
function draw(id,w,h,paint){
 if(process.argv.includes('--pet-faces-only')&&!['slime_waiting','slime_open_mouth'].includes(id))return;
 if(process.argv.includes('--new-only')&&!['catalyst','pet_food','guard_charm'].includes(id))return;
 let p=Buffer.alloc(w*h*4);const color=s=>s.match(/../g).map(v=>parseInt(v,16));
 const dot=(x,y,c)=>{if(x<0||y<0||x>=w||y>=h)return;let i=(y*w+x)*4;p[i]=c[0];p[i+1]=c[1];p[i+2]=c[2];p[i+3]=255;};
 const rect=(x,y,rw,rh,s)=>{let c=color(s);for(let yy=y;yy<y+rh;yy++)for(let xx=x;xx<x+rw;xx++)dot(xx,yy,c);};
 const poly=(points,s)=>{let c=color(s);for(let y=0;y<h;y++)for(let x=0;x<w;x++){let inside=false;for(let i=0,j=points.length-1;i<points.length;j=i++){let a=points[i],b=points[j];if((a[1]>y+.5)!=(b[1]>y+.5)&&(x+.5)<(b[0]-a[0])*(y+.5-a[1])/(b[1]-a[1])+a[0])inside=!inside;}if(inside)dot(x,y,c);}};
 const ellipse=(cx,cy,rx,ry,s)=>{let c=color(s);for(let y=0;y<h;y++)for(let x=0;x<w;x++)if(((x+.5-cx)/rx)**2+((y+.5-cy)/ry)**2<=1)dot(x,y,c);};
 paint({rect,poly,ellipse});let header=Buffer.alloc(13);header.writeUInt32BE(w);header.writeUInt32BE(h,4);header[8]=8;header[9]=6;
 let rows=Buffer.alloc((w*4+1)*h);for(let y=0;y<h;y++)p.copy(rows,y*(w*4+1)+1,y*w*4,(y+1)*w*4);
 fs.writeFileSync(`${root}/${id}.png`,Buffer.concat([Buffer.from([137,80,78,71,13,10,26,10]),chunk('IHDR',header),chunk('IDAT',zlib.deflateSync(rows)),chunk('IEND',Buffer.alloc(0))]));
 const meta=`${root}/${id}.png.meta`;if(!fs.existsSync(meta))fs.writeFileSync(meta,`fileFormatVersion: 2\nguid: ${crypto.randomUUID().replaceAll('-','')}\nTextureImporter:\n  textureType: 0\n  alphaIsTransparency: 1\n  mipmaps:\n    enableMipMap: 0\n  textureSettings:\n    filterMode: 0\n    wrapU: 1\n    wrapV: 1\n`);
 const metadata=fs.readFileSync(meta,'utf8');
 if(!metadata.includes('buildTarget: DefaultTexturePlatform'))fs.appendFileSync(meta,'  serializedVersion: 13\n  maxTextureSize: 2048\n  nPOTScale: 0\n  platformSettings:\n  - serializedVersion: 4\n    buildTarget: DefaultTexturePlatform\n    maxTextureSize: 2048\n    textureFormat: 4\n    textureCompression: 0\n    overridden: 0\n');
}
draw('staff',32,64,({rect,poly,ellipse})=>{rect(13,22,8,38,'28364D');rect(15,24,4,34,'B77843');rect(15,25,2,31,'E3AD67');poly([[6,9],[10,5],[25,6],[29,13],[24,25],[11,25]],'28364D');poly([[9,10],[13,8],[24,9],[25,16],[21,23],[13,22]],'CF9652');poly([[17,2],[25,12],[17,21],[9,12]],'28364D');poly([[17,5],[22,12],[17,18],[12,12]],'5ACDEE');poly([[17,5],[17,16],[12,12]],'B9F5FF');ellipse(14,10,2,2,'FFFFFF');rect(12,40,10,4,'28364D');rect(13,40,8,2,'F2D078');});
draw('water',32,32,({poly,rect})=>{poly([[16,2],[28,13],[24,25],[16,30],[5,24],[3,13]],'28364D');poly([[16,5],[25,14],[22,23],[16,27],[8,22],[6,14]],'278ED1');poly([[16,5],[16,24],[7,14]],'73D5FF');poly([[16,6],[23,14],[16,18]],'B1EEFF');rect(10,10,3,5,'FFFFFF');rect(9,12,5,2,'FFFFFF');});
draw('fire',32,32,({poly,rect})=>{poly([[17,1],[27,12],[26,25],[16,31],[5,25],[4,14],[10,8],[11,16]],'28364D');poly([[17,5],[24,14],[23,23],[16,27],[8,23],[7,15],[12,18]],'F47D49');poly([[17,10],[20,18],[19,24],[13,24],[10,20]],'FFD575');rect(13,18,3,5,'FFF5BC');});
draw('shoes',64,32,({poly,rect})=>{poly([[10,4],[25,4],[25,16],[31,20],[31,28],[5,28],[3,23],[8,17]],'28364D');poly([[12,7],[22,7],[22,17],[28,22],[28,25],[7,25],[7,22],[11,18]],'A56B48');rect(10,11,13,4,'E8B960');rect(15,11,4,4,'FFF0A9');poly([[38,3],[53,3],[53,15],[61,20],[61,28],[34,28],[32,22],[37,17]],'28364D');poly([[40,6],[50,6],[50,17],[58,22],[58,25],[36,25],[36,22],[40,18]],'CB9160');rect(39,10,13,4,'E8B960');rect(44,10,4,4,'FFF0A9');rect(7,25,21,2,'664936');rect(36,25,22,2,'664936');});
draw('slime',64,64,({ellipse,rect,poly})=>{ellipse(32,53,25,5,'D4E8E0');ellipse(32,35,26,23,'28364D');ellipse(32,35,23,20,'65C9AB');ellipse(29,30,20,16,'8CE2BF');ellipse(21,23,7,4,'D1FFE4');rect(23,32,4,8,'28364D');rect(38,32,4,8,'28364D');rect(24,32,1,2,'FFFFFF');rect(39,32,1,2,'FFFFFF');poly([[29,43],[33,45],[37,42],[35,47],[31,48]],'28364D');ellipse(19,41,4,2,'EFABB8');ellipse(46,41,4,2,'EFABB8');});
for(const [id,height] of [['slime_waiting',3],['slime_open_mouth',6]])draw(id,64,64,({ellipse,rect})=>{
 ellipse(32,53,25,5,'D4E8E0');ellipse(32,35,26,23,'28364D');ellipse(32,35,23,20,'65C9AB');ellipse(29,30,20,16,'8CE2BF');ellipse(21,23,7,4,'D1FFE4');
 rect(23,31,4,8,'28364D');rect(38,31,4,8,'28364D');rect(24,31,1,2,'FFFFFF');rect(39,31,1,2,'FFFFFF');
 ellipse(19,41,4,2,'EFABB8');ellipse(46,41,4,2,'EFABB8');
 ellipse(33,45,6,height,'28364D');ellipse(33,45,4,height-1,'67354C');ellipse(33,45+height*.4,3,Math.max(1,height*.3),'EFABB8');
});
draw('bag',48,48,({rect,poly})=>{poly([[16,4],[31,4],[34,12],[40,16],[40,41],[8,41],[8,16],[13,12]],'28364D');rect(18,7,11,8,'E1B876');rect(12,15,24,23,'B78352');rect(15,25,18,12,'E6BB7E');rect(14,23,20,4,'28364D');rect(22,22,5,7,'F8E4A9');rect(12,16,24,3,'EDC990');});
draw('catalyst',32,32,({poly,rect})=>{poly([[16,1],[28,13],[25,25],[16,31],[5,25],[3,13]],'28364D');poly([[16,5],[24,14],[21,23],[16,27],[9,22],[7,14]],'A485E6');poly([[16,5],[16,25],[9,14]],'DED2FF');rect(3,12,8,4,'F4C567');poly([[2,14],[9,8],[9,21]],'F4C567');});
draw('pet_food',32,32,({ellipse,rect})=>{ellipse(8,8,6,6,'28364D');ellipse(24,24,6,6,'28364D');rect(7,6,20,20,'28364D');ellipse(8,8,4,4,'EFC679');ellipse(24,24,4,4,'EFC679');rect(9,9,15,14,'CC914C');rect(12,10,9,5,'F6DA9B');ellipse(19,20,2,2,'935B37');});
draw('guard_charm',32,32,({poly,rect})=>{poly([[4,4],[28,4],[27,20],[16,31],[5,20]],'28364D');poly([[7,7],[25,7],[24,19],[16,27],[8,19]],'53AE9B');poly([[9,9],[16,9],[16,24],[10,18]],'A5E8CF');rect(13,10,6,12,'F8E3A0');rect(10,13,12,5,'F8E3A0');});
for(const dir of ['Assets/Resources','Assets/Resources/PrototypeItems'])if(!fs.existsSync(`${dir}.meta`))fs.writeFileSync(`${dir}.meta`,`fileFormatVersion: 2\nguid: ${crypto.randomUUID().replaceAll('-','')}\nfolderAsset: yes\nDefaultImporter:\n  externalObjects: {}\n  userData:\n  assetBundleName:\n  assetBundleVariant:\n`);
console.log('Updated requested transparent prototype icons and preserved existing GUIDs.');
