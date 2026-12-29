const base=(import.meta.env?.VITE_API_URL||'').replace(/\/$/,'')
export async function api(path,{method='GET',body,token}={}){
  const headers={'Accept':'application/json'}
  if(body!==undefined)headers['Content-Type']='application/json'
  if(token)headers.Authorization='Bearer '+token
  let response
  try{response=await fetch(base+path,{method,headers,body:body===undefined?undefined:JSON.stringify(body)})}
  catch{throw new Error('The API is not reachable. Check the backend and try again. A free cloud API may need a minute to wake.')}
  if(response.status===204)return null
  let result
  try{result=await response.json()}catch{result={}}
  if(!response.ok){
    const e=new Error(result.message||result.detail||({401:'Sign in with a valid email and password, or sign in again.',403:'You do not have permission.',429:'Too many requests. Wait a minute.',503:'A backend service is not ready. Email delivery may need configuration.'}[response.status])||('Request failed ('+response.status+').'))
    e.status=response.status;throw e
  }
  return result
}
export const money=v=>v===null||v===undefined?'—':new Intl.NumberFormat('en-IN',{style:'currency',currency:'INR',maximumFractionDigits:0}).format(v)
export const number=v=>v===null||v===undefined?'—':new Intl.NumberFormat('en-IN',{maximumFractionDigits:2}).format(v)
export const date=v=>v?new Date(v.length===10?v+'T00:00:00':v).toLocaleDateString('en-IN',{day:'numeric',month:'short',year:'numeric'}):'—'
export const typeLabel=v=>({ResidentialPlot:'Residential plot',RevenueLand:'Revenue land',CommercialLand:'Commercial land',Other:'Other'}[v]||v||'—')
export const categories=['Infrastructure','ResidentialLayout','MarketListing','PublicFacility','LandUse','Connectivity']
export const states=['Proposed','Approved','Underway','Operational','Published','Advertised','Unconfirmed']
export const sourceTypes=['Government','CompanyDisclosure','Developer','MarketListing','News','Other']
export const propertyTypes=['ResidentialPlot','RevenueLand','CommercialLand','Other']
export function researchPayload(f){
  const rates=f.rates.trim()===''?[]:f.rates.split(',').map(s=>Number(s.trim()))
  const latitude=Number(f.latitude),longitude=Number(f.longitude),radiusKm=Number(f.radiusKm)
  if(f.latitude.trim()===''||f.longitude.trim()===''||!Number.isFinite(latitude)||!Number.isFinite(longitude))throw new Error('Enter valid coordinates or pick a point on the map.')
  if(rates.some(x=>!Number.isFinite(x))||f.rates.split(',').some(s=>f.rates.trim()!==''&&s.trim()===''))throw new Error('Separate valid scenario rates with commas.')
  return {title:f.title.trim(),latitude,longitude,radiusKm,propertyType:f.propertyType,areaSqFt:f.area===''?null:Number(f.area),quotedPrice:f.price===''?null:Number(f.price),years:rates.length?Number(f.years):null,growthRates:rates}
}

export async function searchLocations(query){
  const value=String(query||'').trim()
  if(value.length<3||value.length>120)throw new Error('Enter at least 3 and at most 120 characters.')
  return api('/api/locations/search?q='+encodeURIComponent(value))
}
