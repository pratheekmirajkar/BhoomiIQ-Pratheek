import {useEffect,useRef} from 'react'
import L from 'leaflet'
export default function PropertyMap({lat,lon,radius=5,hits=[],onPick}){
  const node=useRef(null),map=useRef(null),layer=useRef(null),pick=useRef(onPick),lastPoint=useRef(null)
  pick.current=onPick
  useEffect(()=>{
    const m=L.map(node.current,{scrollWheelZoom:true}).setView([12.30,76.65],11)
    map.current=m
    L.tileLayer('https://tile.openstreetmap.org/{z}/{x}/{y}.png',{maxZoom:19,attribution:'&copy; <a href="https://www.openstreetmap.org/copyright" target="_blank" rel="noreferrer">OpenStreetMap</a> contributors'}).addTo(m)
    layer.current=L.layerGroup().addTo(m)
    m.on('click',e=>pick.current?.(e.latlng.lat,e.latlng.lng))
    const observer=new ResizeObserver(()=>m.invalidateSize());observer.observe(node.current)
    return()=>{observer.disconnect();m.remove();map.current=null}
  },[])
  useEffect(()=>{
    const m=map.current,l=layer.current;if(!m||!l)return
    l.clearLayers()
    if(!Number.isFinite(lat)||!Number.isFinite(lon)||lat< -90||lat>90||lon< -180||lon>180){lastPoint.current=null;return}
    L.circle([lat,lon],{radius:Number.isFinite(radius)?Math.max(0,Math.min(radius,10))*1000:0,color:'#237a60',fillOpacity:.09,weight:1,dashArray:'5 5'}).addTo(l)
    L.circleMarker([lat,lon],{radius:9,color:'#fff',weight:3,fillColor:'#17654d',fillOpacity:1}).bindPopup('Selected research location').addTo(l)
    for(const hit of hits){
      const popup=document.createElement('span');popup.textContent=hit.title+' · '+hit.locationPrecision+' location'
      L.circleMarker([hit.latitude,hit.longitude],{radius:5,color:'#fff',weight:1,fillColor:hit.category==='MarketListing'?'#b77923':'#3979ad',fillOpacity:.9}).bindPopup(popup).addTo(l)
    }
    if(!lastPoint.current||lastPoint.current[0]!==lat||lastPoint.current[1]!==lon){m.setView([lat,lon],(lastPoint.current?m.getZoom():Math.max(12,m.getZoom())),{animate:false});lastPoint.current=[lat,lon]}
  },[lat,lon,radius,hits])
  return <div className="map" ref={node} aria-label="Interactive property map; click to select coordinates"/>
}
