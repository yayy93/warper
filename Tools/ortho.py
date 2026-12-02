import sys, math
sys.argv=[sys.argv[0]]+sys.argv[1:]
import plates_src as P
def ortho(times, clat, clon, size=220, fname="ortho.png", rel=False):
    P.prepare()
    rows=[]
    c=P.vec(clat,clon); up=(0,0,1); e=P.norm(P.cross(up,c)); n=P.cross(c,e)
    for t in times:
        if rel:
            inv={p["id"]:P.qconj(P.qmul(P.qconj(P.abs_quat(P.BYID["africa"],t)),P.abs_quat(p,t))) for p in P.PLATES}
        else:
            inv={p["id"]:P.qconj(P.abs_quat(p,t)) for p in P.PLATES}
        for j in range(size):
            row=[]
            for i in range(size):
                x=(i+0.5)/size*2-1; y=1-(j+0.5)/size*2
                r2=x*x+y*y
                if r2>1: row+= [0,0,0]; continue
                z=math.sqrt(1-r2)
                v=tuple(c[k]*z+e[k]*x+n[k]*y for k in range(3))
                la,lo=P.latlon(v)
                col=(20,40,80)
                if abs(la%30)<0.8 or abs(lo%30)<0.8: col=(50,60,100)
                if abs(la)<0.8: col=(90,90,140)
                for p in P.PLATES:
                    m=P.qrot(inv[p["id"]],v)
                    if P.dot(m,p["_c"])<-0.2: continue
                    if any(P.inside(P.project(p["_c"],m),poly) for poly in p["_polys"]):
                        col=tuple(int(255*q) for q in p["color"]);break
                row+=col
            rows.append(row)
        rows.append([255]*(size*3))
    P.write_png(P.os.path.join(P.HERE,fname),size,len(rows),rows)
if __name__=="__main__":
    a=sys.argv[1:]
    clat,clon=float(a[0]),float(a[1]); rel=a[2]=="rel"; ts=[float(x) for x in a[3:]]
    ortho(ts,clat,clon,rel=rel)
