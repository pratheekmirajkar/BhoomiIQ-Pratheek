import React,{useState,useEffect,useMemo,useCallback,useRef} from 'react'
import {MapPin, LayoutDashboard, Search, Bookmark, GitCompareArrows, Settings, ArrowRight, LogIn, LogOut, Menu, X, ShieldCheck, ExternalLink, Layers, Map, ChevronRight, CircleAlert, RefreshCw, Printer, Database, Plus, Check, Eye, Trash2, Clock, Info, ChartNoAxesCombined, Mail, Users, ChevronDown} from 'lucide-react'
import PropertyMap from './PropertyMap.jsx'
import UserManagement from './UserManagement.jsx'
import {api,money,number,date,typeLabel,categories,states,sourceTypes,propertyTypes,researchPayload,searchLocations} from './api.js'

const blankForm={title:'',latitude:'',longitude:'',radiusKm:'5',propertyType:'ResidentialPlot',area:'',price:'',years:'10',rates:''}
const newEvidence={title:'',category:'Infrastructure',status:'Proposed',sourceType:'Government',area:'',summary:'',sourceUrl:'',sourceName:'',publishedOn:'',checkedOn:new Date().toISOString().slice(0,10),latitude:'',longitude:'',locationPrecision:'Area',propertyType:'ResidentialPlot',askingPricePerSqFt:'',listingAreaSqFt:'',active:true}
const nav=[{id:'research',label:'Research',icon:Search},{id:'saved',label:'Saved reports',icon:Bookmark},{id:'compare',label:'Compare properties',icon:GitCompareArrows}]
const human=(s)=>String(s||'').replace(/([a-z])([A-Z])/g,'$1 $2')
function getSession(){try{const x=JSON.parse(sessionStorage.getItem('bhoomiiq-session')||'null');return x&&Date.parse(x.expiresAt)>Date.now()?x:null}catch{return null}}
function initialAuth(){const params=new URLSearchParams(window.location.search);const flow=['/verify','/reset'].includes(window.location.pathname)?window.location.pathname.slice(1):null;const values={flow,email:params.get('email')||'',token:params.get('token')||''};if(flow)history.replaceState({},'',window.location.pathname);return values}
const emailFlow=initialAuth()
function Notice({children,kind='info'}){if(!children)return null;return <div className={'notice '+kind} role={kind==='error'?'alert':'status'}>{kind==='error'?<CircleAlert size={18}/>:<Info size={18}/>}<span>{children}</span></div>}
function Field({label,hint,children,className=''}){return <label className={'field '+className}><span>{label}</span>{children}{hint&&<small>{hint}</small>}</label>}
function Select({value,onChange,options,labels}){return <select value={value} onChange={e=>onChange(e.target.value)}>{options.map(x=><option value={x} key={x}>{labels?labels(x):human(x)}</option>)}</select>}
function Status({value}){return <span className={'status '+(value==='Operational'||value==='Approved'?'positive':value==='Proposed'||value==='Unconfirmed'?'warning':'neutral')}>{human(value)}</span>}
function Brand(){return <div className="brand"><span className="brand-mark"><Layers size={22}/></span><div><b>Bhoomi<span>IQ</span></b><small>Property intelligence</small></div></div>}
function App(){
  const [session,setSession]=useState(getSession),[page,setPage]=useState(emailFlow.flow?'auth':'research'),[drawer,setDrawer]=useState(false),[mapExpanded,setMapExpanded]=useState(false)
  const mapPanel=useRef(null),mapToggle=useRef(null),profileRef=useRef(null),profileButton=useRef(null)
  const [profileOpen,setProfileOpen]=useState(false)
  useEffect(()=>{
    if(!profileOpen)return
    const outside=e=>{if(!profileRef.current?.contains(e.target))setProfileOpen(false)}
    const key=e=>{if(e.key==='Escape'){setProfileOpen(false);profileButton.current?.focus()}}
    document.addEventListener('pointerdown',outside);document.addEventListener('keydown',key)
    return()=>{document.removeEventListener('pointerdown',outside);document.removeEventListener('keydown',key)}
  },[profileOpen])
  const [authMode,setAuthMode]=useState(emailFlow.flow||'login'),[form,setForm]=useState(blankForm),[report,setReport]=useState(null),[saved,setSaved]=useState([]),[selected,setSelected]=useState([]),[comparisons,setComparisons]=useState([]),[busy,setBusy]=useState(false),[error,setError]=useState(''),[notice,setNotice]=useState(''),[savedSnapshot,setSavedSnapshot]=useState(false),[locationQuery,setLocationQuery]=useState(''),[locations,setLocations]=useState([]),[locationBusy,setLocationBusy]=useState(false)
  const navTo=(id)=>{setPage(id);setProfileOpen(false);setDrawer(false);setMapExpanded(false);setError('');setNotice('');window.scrollTo({top:0,behavior:'smooth'})}
  const authTo=(mode='login')=>{setAuthMode(mode);navTo('auth')}
  const newResearch=()=>{setForm({...blankForm});setReport(null);setSavedSnapshot(false);navTo('research')}
  const update=(key,value)=>setForm(f=>({...f,[key]:value}))
  const token=session?.token
  const isAdmin=session?.roles?.includes('Admin')
  function signIn(x){setSession(x);sessionStorage.setItem('bhoomiiq-session',JSON.stringify(x));setPage('research');setNotice('Signed in. You can now save reports.')}
  function signOut(){setProfileOpen(false);setSession(null);sessionStorage.removeItem('bhoomiiq-session');setSaved([]);setSelected([]);setComparisons([]);newResearch()}
  const fetchSaved=useCallback(async()=>{if(!token)return;try{setSaved(await api('/api/reports/',{token}))}catch(e){setError(e.message)}},[token])
  useEffect(()=>{if(token)fetchSaved()},[token,fetchSaved])
  async function findLocations(e){\n    e?.preventDefault();setError('');setNotice('');setLocations([]);setLocationBusy(true)\n    try{setLocations(await searchLocations(locationQuery))}catch(e){setError(e.message)}finally{setLocationBusy(false)}\n  }\n  function chooseLocation(location){update('latitude',String(location.latitude));update('longitude',String(location.longitude));if(!form.title.trim())update('title',location.label.split(',')[0].slice(0,120));setReport(null);setSavedSnapshot(false);setLocations([]);setNotice('Location selected. Coordinates were filled from '+location.sourceName+'. Verify the map pin before generating a report.')}\n  async function run(e,refresh=false){
    e?.preventDefault();setError('');setNotice('');setBusy(true)
    try{const input=refresh&&report&&!changedInputs?report.input:researchPayload(form);const result=await api('/api/demo/research/refresh',{method:'POST',body:input});setReport(result);setSavedSnapshot(false);setNotice(refresh?'Research report updated. See market source status below.':'Research complete. Review the evidence and limitations below.')}
    catch(e){setError(e.message)}finally{setBusy(false)}
  }
  async function saveReport(){
    if(!session){authTo();return}
    setBusy(true);setError('');setNotice('')
    try{const result=await api('/api/reports/',{method:'POST',body:report.input,token});setReport(result.report);setSavedSnapshot(true);await fetchSaved();setNotice('Saved a fresh evidence snapshot to your reports.')}
    catch(e){setError(e.message)}finally{setBusy(false)}
  }
  async function openReport(id){
    setBusy(true);setError('');try{const x=await api('/api/reports/'+id,{token});setReport(x.report);setSavedSnapshot(true);const f=x.report.input;setForm({title:f.title,latitude:String(f.latitude),longitude:String(f.longitude),radiusKm:String(f.radiusKm),propertyType:f.propertyType,area:f.areaSqFt==null?'':String(f.areaSqFt),price:f.quotedPrice==null?'':String(f.quotedPrice),years:String(f.years||10),rates:(f.growthRates||[]).join(',')});navTo('research');setNotice('Opened saved evidence snapshot.')}
    catch(e){setError(e.message)}finally{setBusy(false)}
  }
  async function removeReport(id){if(!window.confirm('Delete this saved report?'))return;try{await api('/api/reports/'+id,{method:'DELETE',token});setSelected(x=>x.filter(y=>y!==id));setComparisons([]);await fetchSaved();setNotice('Report deleted.')}catch(e){setError(e.message)}}
  function toggle(id){setComparisons([]);setSelected(prev=>prev.includes(id)?prev.filter(x=>x!==id):prev.length<3?[...prev,id]:prev)}
  async function compare(){setBusy(true);setError('');try{setComparisons(await api('/api/reports/compare',{method:'POST',token,body:{reportIds:selected}}))}catch(e){setError(e.message)}finally{setBusy(false)}}
  const shownHits=report?.evidence??[]
  useEffect(()=>{
    if(!mapExpanded)return
    const previousOverflow=document.body.style.overflow
    document.body.style.overflow='hidden'
    mapToggle.current?.focus()
    const handleKey=e=>{
      if(e.key==='Escape'){e.preventDefault();setMapExpanded(false);return}
      if(e.key!=='Tab')return
      const controls=[...(mapPanel.current?.querySelectorAll('button:not([disabled]),a[href],input:not([disabled]),[tabindex="0"]')||[])]
      if(!controls.length)return
      const first=controls[0],last=controls[controls.length-1]
      if(e.shiftKey&&document.activeElement===first){e.preventDefault();last.focus()}
      else if(!e.shiftKey&&document.activeElement===last){e.preventDefault();first.focus()}
    }
    window.addEventListener('keydown',handleKey)
    return()=>{document.body.style.overflow=previousOverflow;window.removeEventListener('keydown',handleKey);mapToggle.current?.focus()}
  },[mapExpanded])
  const reportMatches=report&&Number(form.latitude)===report.input.latitude&&Number(form.longitude)===report.input.longitude&&Number(form.radiusKm)===report.input.radiusKm
  const changedInputs=useMemo(()=>{
    if(!report)return false
    try {
      const current=researchPayload(form),saved=report.input
      return Object.keys(current).some(k=>JSON.stringify(current[k]??null)!==JSON.stringify(saved[k]??null))
    }catch{return true}
  },[report,form])
  return <div className="app-shell">
    <aside className={'sidebar '+(drawer?'open':'')}><Brand/><div className="workspace"><div className="workspace-icon"><MapPin size={17}/></div><div><b>Mysuru region</b><small>Research workspace</small></div></div>
      <nav aria-label="Main navigation">{nav.map(n=><button key={n.id} className={'nav-item '+(page===n.id?'active':'')} aria-current={page===n.id?'page':undefined} onClick={()=>navTo(n.id)}><n.icon size={19}/>{n.label}{n.id==='saved'&&session&&saved.length>0&&<span className="nav-count">{saved.length}</span>}</button>)}
      {isAdmin&&<button className={'nav-item '+(page==='users'?'active':'')} aria-current={page==='users'?'page':undefined} onClick={()=>navTo('users')}><Users size={19}/>User management</button>}{isAdmin&&<button className={'nav-item '+(page==='admin'?'active':'')} aria-current={page==='admin'?'page':undefined} onClick={()=>navTo('admin')}><Database size={19}/>Evidence library</button>}</nav>
      <div className="sidebar-bottom"><div className="plan"><ShieldCheck size={21}/><div><b>Free MVP</b><small>No payment required</small></div></div>{!session&&<button className="nav-item" disabled={busy} onClick={()=>authTo()}><LogIn size={18}/>Sign in</button>}</div>
    </aside>
    {drawer&&<button aria-label="Close navigation" className="overlay" onClick={()=>setDrawer(false)}/>}
    <div className="main-shell">
      <header className="topbar"><div className="breadcrumb"><button className="icon-btn mobile" aria-label="Open menu" onClick={()=>setDrawer(true)}><Menu size={22}/></button><span>Workspace</span><ChevronRight size={14}/><b>{page==='research'?'Property research':page==='saved'?'Saved reports':page==='compare'?'Compare':page==='admin'?'Evidence library':page==='users'?'User management':'Account'}</b></div><div className="top-actions"><span className="coverage"><span/> Mysuru only</span>{session?<div className="profile-menu" ref={profileRef}><button type="button" className="profile-trigger" ref={profileButton} aria-expanded={profileOpen} aria-controls="profile-dropdown" onClick={()=>setProfileOpen(v=>!v)}><span className="avatar">{session.email.slice(0,2).toUpperCase()}</span><span className="profile-email">{session.email.split('@')[0]}</span><ChevronDown size={16}/></button>{profileOpen&&<div id="profile-dropdown" className="profile-dropdown"><div className="profile-details"><b>{session.email}</b><small>{isAdmin?'Administrator':'Member'}</small></div><button type="button" disabled={busy} onClick={signOut}><LogOut size={17}/>Sign out</button></div>}</div>:<button className="button secondary small" onClick={()=>authTo()}><LogIn size={16}/> Sign in</button>}</div></header>
      <main>
        {page==='research'&&<>
          <div className="page-heading"><div><h1>Property research</h1><p>Understand a location before making a property decision.</p></div><button className="button secondary" disabled={busy} onClick={newResearch}><Plus size={17}/>New research</button></div>
          <div className="research-grid">
            <section className="panel form-panel"><div className="panel-head"><h2>Research a location</h2><p>Enter coordinates or select a point on the map.</p></div>
              <form onSubmit={run} className="research-form">
                <Field label="Report name"><input required maxLength={120} placeholder="e.g. Residential plot research" value={form.title} onChange={e=>update('title',e.target.value)}/></Field>
                <Field label="Find a locality, address or layout"><div className="location-search"><input maxLength="120" placeholder="e.g. Vijayanagar, Huyilalu, Bogadi" value={locationQuery} onChange={e=>setLocationQuery(e.target.value)}/><button className="button secondary" type="button" disabled={locationBusy||locationQuery.trim().length<3} onClick={findLocations}>{locationBusy?<RefreshCw size={16} className="spin"/>:<Search size={16}/>} Search</button></div><small>One search when you press Search; not live autocomplete. Free OpenStreetMap results, limited to Mysuru-area coverage.</small></Field>{locations.length>0&&<div className="location-results" aria-label="Location search results">{locations.map(location=><button type="button" className="location-result" key={location.id} onClick={()=>chooseLocation(location)}><b>{location.label.split(',')[0]}</b><span>{location.label}</span><small>{location.locationPrecision} · {location.sourceName}</small></button>)}</div>}<div className="two"><Field label="Latitude"><input required type="number" step="any" value={form.latitude} onChange={e=>update('latitude',e.target.value)}/></Field><Field label="Longitude"><input required type="number" step="any" value={form.longitude} onChange={e=>update('longitude',e.target.value)}/></Field></div>
                <Field label="Search radius"><Select value={form.radiusKm} onChange={v=>update('radiusKm',v)} options={['0.5','1','2','3','5','10']} labels={v=>v+' km'}/></Field>
                <Field label="Property type"><Select value={form.propertyType} onChange={v=>update('propertyType',v)} options={propertyTypes} labels={typeLabel}/></Field>
                <div className="two"><Field label="Area (sq. ft.)"><input type="number" min="1" placeholder="Optional" value={form.area} onChange={e=>update('area',e.target.value)}/></Field><Field label="Quoted price (₹)"><input type="number" min="1" placeholder="Optional" value={form.price} onChange={e=>update('price',e.target.value)}/></Field></div>
                <details className="scenario-fields"><summary>Optional growth scenarios</summary><div className="two"><Field label="Years"><input type="number" min="1" max="20" value={form.years} onChange={e=>update('years',e.target.value)}/></Field><Field label="Annual rates (%)" hint="Comma-separated assumptions"><input placeholder="e.g. 4, 8, 12" value={form.rates} onChange={e=>update('rates',e.target.value)}/></Field></div></details>
                <button className="button primary wide" disabled={busy} type="submit">{busy?<RefreshCw size={18} className="spin"/>:<Search size={18}/>} {busy?'Researching…':'Generate research report'}<ArrowRight size={17}/></button>
              </form>
            </section>
            <section ref={mapPanel} className={'panel map-panel '+(mapExpanded?'map-expanded':'')} role={mapExpanded?'dialog':undefined} aria-modal={mapExpanded?true:undefined} aria-label="Location map"><div className="panel-head map-head"><div><h2>Location map</h2><p>Click to select a location. Scroll to zoom and drag to pan.</p></div><button ref={mapToggle} type="button" className="button secondary small" aria-expanded={mapExpanded} onClick={()=>setMapExpanded(v=>!v)}>{mapExpanded?<X size={16}/>:<Map size={16}/>} {mapExpanded?'Close map':'Map view'}</button></div><PropertyMap lat={form.latitude.trim()?Number(form.latitude):NaN} lon={form.longitude.trim()?Number(form.longitude):NaN} radius={Number(form.radiusKm)} hits={reportMatches?shownHits:[]} onPick={(lat,lon)=>setForm(f=>({...f,latitude:lat.toFixed(6),longitude:lon.toFixed(6)}))}/><div className="map-legend"><span><i className="dot green"/>Selected point</span><span><i className="dot blue"/>Development evidence</span><span><i className="dot gold"/>Asking listing</span></div><div className="map-note">Search radius is straight-line distance. Map markers are approximate when a source provides only a locality, not survey boundaries.</div></section>
          </div>
          <Notice kind="error">{error}</Notice><Notice>{notice}</Notice>
          {report?<ReportView report={report} changedInputs={changedInputs} savedSnapshot={savedSnapshot} onSave={saveReport} onRefresh={()=>run(null,true)} busy={busy} session={session}/>:<section className="empty-report panel"><span className="empty-icon"><ChartNoAxesCombined size={25}/></span><div><h2>Evidence-based reports</h2><p>Generate a report to see nearby development sources, advertised property comparisons and optional appreciation scenarios.</p></div><span className="quality"><ShieldCheck size={17}/> Sources, not speculation</span></section>}
        </>}
        {page==='saved'&&<><div className="page-heading"><div><h1>Saved reports</h1><p>Revisit your private research snapshots.</p></div><button className="button primary" onClick={newResearch}><Plus size={17}/>New research</button></div><Notice kind="error">{error}</Notice><Notice>{notice}</Notice>{!session?<AuthPrompt authTo={authTo}/>:saved.length===0?<div className="panel centered"><Bookmark size={32}/><h2>No saved reports</h2><p>Generate your first property report and save it here.</p><button className="button primary" onClick={()=>navTo('research')}>Research a property</button></div>:<div className="saved-grid">{saved.map(x=><article className="panel saved-card" key={x.id}><div className="saved-icon"><Bookmark size={20}/></div><h2>{x.title}</h2><p>Saved {date(x.createdAt)}</p><div className="saved-actions"><button className="button secondary small" onClick={()=>openReport(x.id)}><Eye size={15}/>View</button><button className="button ghost small" onClick={()=>{toggle(x.id);navTo('compare')}}><GitCompareArrows size={15}/>Compare</button><button className="icon-btn danger" aria-label={'Delete '+x.title} onClick={()=>removeReport(x.id)}><Trash2 size={17}/></button></div></article>)}</div>}</>}
        {page==='compare'&&<><div className="page-heading"><div><h1>Compare properties</h1><p>Select two or three saved reports. Values are shown with their source limitations.</p></div></div><Notice kind="error">{error}</Notice>{!session?<AuthPrompt authTo={authTo}/>:<><section className="panel compare-select"><h2>Select reports</h2>{saved.length===0?<p>Save at least two reports to compare them.</p>:<div className="select-list">{saved.map(x=><label className={'check-card '+(selected.includes(x.id)?'selected':'')} key={x.id}><input type="checkbox" checked={selected.includes(x.id)} disabled={!selected.includes(x.id)&&selected.length>=3} onChange={()=>toggle(x.id)}/><span><b>{x.title}</b><small>{date(x.createdAt)}</small></span></label>)}</div>}<button className="button primary" disabled={selected.length<2||busy} onClick={compare}>Compare selected ({selected.length}/3)</button></section>{comparisons.length>0&&<Comparison rows={comparisons} onOpen={openReport}/>}</>}</>}
        {page==='admin'&&isAdmin&&<Admin token={token}/>}
        {page==='users'&&isAdmin&&<UserManagement token={token} currentEmail={session.email}/>}
        {page==='auth'&&<AuthPanel mode={authMode} onMode={setAuthMode} onLogin={signIn}/>}
        <footer className="footer"><span>© BhoomiIQ · Mysuru research MVP</span><span>Indicative research, not certified property valuation.</span></footer>
      </main>
    </div>
  </div>
}
function AuthPrompt({authTo}){return <div className="panel centered"><ShieldCheck size={34}/><h2>Sign in to continue</h2><p>Your saved reports are private to your account.</p><button className="button primary" onClick={()=>authTo()}>Sign in or create account</button></div>}
function ReportView({report,changedInputs,savedSnapshot,onSave,onRefresh,busy,session}){
  const [filter,setFilter]=useState('all'),[includeReviewed,setIncludeReviewed]=useState(false)
  const [clock,setClock]=useState(Date.now)
  useEffect(()=>{const timer=setInterval(()=>setClock(Date.now()),60_000);return()=>clearInterval(timer)},[])
  const e=report.estimate
  const market=report.marketData
  const asOf=market?.lastFetchedAt?new Date(market.lastFetchedAt).toLocaleString('en-IN'):''
  const expired=market?.lastFetchedAt&&Math.max(clock,Date.now())-Date.parse(market.lastFetchedAt)>15*60*1000
  const sourceLabel=e.basis==='Feed'?(e.count?'Feed asking prices':'No current comparable prices'):'Reviewed historical asking prices'
  const visible=report.evidence.filter(x=>includeReviewed||x.origin==='LiveFeed')
  const hits=filter==='all'?visible:visible.filter(x=>x.category===filter)
  return <section className="report" aria-label="Research report">
    <div className="report-heading"><div><div className="eyebrow">{savedSnapshot?'SAVED SNAPSHOT':'RESEARCH REPORT'}</div><h2>{report.input.title}</h2><p>{typeLabel(report.input.propertyType)} · {report.input.radiusKm} km radius · Generated {date(report.generatedAt)}</p></div><div className="button-row"><button className="button secondary" disabled={busy||changedInputs} onClick={onRefresh}><RefreshCw size={17} className={busy?'spin':''}/>Refresh market prices</button><button className="button secondary" onClick={()=>window.print()}><Printer size={17}/>Print / PDF</button><button className="button primary" disabled={busy||changedInputs} onClick={onSave}><Bookmark size={17}/>{session?'Save fresh report':'Sign in to save'}</button></div></div>
    {changedInputs&&<Notice>Research inputs changed. Generate a new report before refreshing or saving.</Notice>}
    <div className={'market-status '+((market?.status==='Fetched'&&!savedSnapshot&&!expired)?'market-ok':'market-neutral')} role="status">
      <Info size={18}/><div><b>{sourceLabel}{savedSnapshot||expired?' · Snapshot':''}</b><p>{market?.message||'Archived reviewed records. This report does not include a live inventory fetch.'}</p>{asOf&&<small>Feed checked: {asOf}{expired?' · Refresh to update.':''}</small>}</div>
    </div>
    <div className="metric-grid"><article className="panel metric"><span>Relevant source records</span><strong>{report.evidence.length}</strong><small>Reviewed records and configured feeds</small></article><article className="panel metric"><span>Comparable listings</span><strong>{e.count}</strong><small>{e.basis==='Feed'?'Feed observations only':'Reviewed advertisements only'}</small></article><article className="panel metric"><span>Median asking rate</span><strong>{money(e.medianAskingRate)}{e.medianAskingRate!=null&&<small>/sq. ft.</small>}</strong><small>{e.medianAskingRate==null?'Insufficient comparable evidence':sourceLabel}</small></article><article className="panel metric"><span>Asking-price indicator</span><strong>{money(e.indicatedValue)}</strong><small>{report.input.areaSqFt?'Area × median rate':'Enter plot area for indicator'}</small></article></div>
    <div className="panel methodology"><ShieldCheck size={23}/><div><h3>How the valuation is calculated</h3><p>{e.explanation}</p><span>Quoted rate: {money(e.quotedRate)} / sq. ft. · Observed asking range: {money(e.lowestAskingRate)} – {money(e.highestAskingRate)} / sq. ft.</span></div></div>
    {report.scenarios.length>0&&<div className="panel scenario-panel"><h2>Your appreciation scenarios</h2><p>Calculated from your quoted price and selected growth assumptions, not a market forecast.</p>{report.scenarios.map((s,i)=><div className="scenario-row" key={i}><div><b>{s.annualRate}% annually</b><small>{s.years} years</small></div><div className="scenario-track"><div style={{width:(s.futureValue/Math.max(1,...report.scenarios.map(y=>y.futureValue))*100)+'%'}}/></div><b>{money(s.futureValue)}</b></div>)}</div>}
    <section className="panel evidence-panel"><div className="panel-head"><div><h2>Research evidence</h2><p>Read the original sources before relying on a finding.</p><label className="check-line evidence-review-toggle"><input type="checkbox" checked={includeReviewed} onChange={e=>setIncludeReviewed(e.target.checked)}/>Include historical reviewed evidence</label></div><Select value={filter} onChange={setFilter} options={['all',...categories]} labels={v=>v==='all'?'All categories':human(v)}/></div>
      {hits.length===0?<div className="empty-inline"><Search size={20}/>No matching current feed records. Historical reviewed evidence can be included above.</div>:<div className="evidence-list">{hits.map(x=><article key={x.id} className="evidence-card"><div className="evidence-top"><div><span className="evidence-category">{human(x.category)}</span><h3>{x.title}</h3></div><div className="evidence-tags"><Status value={x.status}/>{x.category==='MarketListing'&&<span className="status neutral">{x.origin==='LiveFeed'?'Feed observation':'Historical review'}</span>}</div></div><p>{x.summary}</p><div className="evidence-meta"><span><MapPin size={14}/>{x.area} · {number(x.distanceKm)} km {x.locationPrecision==='Area'?'(approx.)':''}</span><span><Clock size={14}/>{x.origin==='LiveFeed'?'Source observed':'Reviewed'} {date(x.checkedOn)}</span>{x.askingPricePerSqFt!=null&&<span>{money(x.askingPricePerSqFt)}/sq.ft. · {number(x.listingAreaSqFt)} sq.ft.</span>}</div><a className="source-link" href={x.sourceUrl} target="_blank" rel="noopener noreferrer">{x.sourceName}<ExternalLink size={13}/></a></article>)}</div>}
    </section>
    <section className="panel limitations"><h2><Info size={19}/> Important limitations</h2><ul>{report.limitations.map((x,i)=><li key={i}>{x}</li>)}</ul></section>
  </section>
}
function Comparison({rows,onOpen}){
  const facts=[['Area (sq. ft.)',r=>number(r.input.areaSqFt)],['Property type',r=>typeLabel(r.input.propertyType)],['Quoted price',r=>money(r.input.quotedPrice)],['Quoted rate / sq. ft.',r=>money(r.estimate.quotedRate)],['Comparable listings',r=>r.estimate.count],['Price evidence',r=>r.estimate.basis==='Feed'?'Feed snapshot':'Reviewed history'],['Feed checked',r=>r.marketData?.lastFetchedAt?new Date(r.marketData.lastFetchedAt).toLocaleString('en-IN'):'—'],['Median asking rate',r=>money(r.estimate.medianAskingRate)],['Asking-price indicator',r=>money(r.estimate.indicatedValue)],['Total source records',r=>r.evidence.length],['Search radius',r=>r.input.radiusKm+' km'],['Research date',r=>date(r.generatedAt)]]
  return <section className="panel comparison"><h2>Property comparison</h2><div className="table-scroll"><table><thead><tr><th>Metric</th>{rows.map(x=><th key={x.id}>{x.title}</th>)}</tr></thead><tbody>{facts.map(([label,fn])=><tr key={label}><th>{label}</th>{rows.map(x=><td key={x.id}>{fn(x.report)}</td>)}</tr>)}<tr><th>Open evidence</th>{rows.map(x=><td key={x.id}><button className="button secondary small" onClick={()=>onOpen(x.id)}>View report</button></td>)}</tr></tbody></table></div><p className="muted">Older reports retain their original evidence snapshot. Differences may reflect source coverage, not relative investment quality.</p></section>
}
function AuthPanel({mode,onMode,onLogin}){
  const [email,setEmail]=useState(emailFlow.email),[password,setPassword]=useState(''),[busy,setBusy]=useState(false),[error,setError]=useState(''),[notice,setNotice]=useState('')
  useEffect(()=>{setError('');setNotice('');setPassword('')},[mode])
  const titles={login:'Sign in',register:'Create your account',forgot:'Reset your password',resend:'Resend verification',verify:'Verify email',reset:'Set a new password'}
  async function submit(e){e.preventDefault();setBusy(true);setError('');setNotice('')
    try{
      const body={email};if(['login','register','reset'].includes(mode))body.password=password;if(['verify','reset'].includes(mode))body.token=emailFlow.token
      const x=await api('/api/auth/'+mode,{method:'POST',body})
      if(mode==='login'){onLogin(x);return}
      setNotice(x.message||'Request completed.');setPassword('')
    }catch(e){setError(e.message)}finally{setBusy(false)}
  }
  return <div className="auth-wrap"><section className="panel auth-card"><Brand/><h1>{titles[mode]}</h1><p>{mode==='login'?'Access your private saved property research.':mode==='register'?'Create a free account. We will send a verification email.':mode==='verify'?'Confirm the email address associated with your account.':'Follow the instructions to securely manage your account.'}</p>
    <form onSubmit={submit}><Field label="Email"><input type="email" required autoComplete="email" value={email} onChange={e=>setEmail(e.target.value)} readOnly={mode==='verify'||mode==='reset'}/></Field>{['login','register','reset'].includes(mode)&&<Field label="Password" hint={mode!=='login'?'12+ characters, uppercase, lowercase, digit and symbol.':null}><input type="password" required minLength={12} maxLength={128} autoComplete={mode==='login'?'current-password':'new-password'} value={password} onChange={e=>setPassword(e.target.value)}/></Field>}<button className="button primary wide" disabled={busy||(['verify','reset'].includes(mode)&&!emailFlow.token)}>{busy?'Please wait…':titles[mode]}<ArrowRight size={17}/></button></form><Notice kind="error">{error}</Notice><Notice>{notice}</Notice>
    <div className="auth-links">{mode==='login'?<><button onClick={()=>onMode('register')}>Create an account</button><button onClick={()=>onMode('forgot')}>Forgot password?</button><button onClick={()=>onMode('resend')}>Resend verification</button></>:<><button onClick={()=>onMode('login')}>Back to sign in</button>{(mode==='register'||mode==='verify')&&<button onClick={()=>onMode('resend')}>Resend verification email</button>}</>}</div>
  </section></div>
}
function Admin({token}){
  const [rows,setRows]=useState([]),[form,setForm]=useState(newEvidence),[editing,setEditing]=useState(null),[page,setPage]=useState(1),[notice,setNotice]=useState(''),[error,setError]=useState(''),[busy,setBusy]=useState(false)
  const load=useCallback(async()=>{try{setRows(await api('/api/admin/evidence/?page='+page,{token}))}catch(e){setError(e.message)}},[page,token])
  useEffect(()=>{load()},[load])
  const change=(k,v)=>setForm(f=>({...f,[k]:v}))
  function edit(x){setEditing(x.id);setForm({...x,publishedOn:x.publishedOn||'',propertyType:x.propertyType||'ResidentialPlot',askingPricePerSqFt:x.askingPricePerSqFt??'',listingAreaSqFt:x.listingAreaSqFt??''});window.scrollTo({top:0,behavior:'smooth'})}
  async function save(e){e.preventDefault();setBusy(true);setError('');setNotice('');try{const payload={...form,latitude:Number(form.latitude),longitude:Number(form.longitude),publishedOn:form.publishedOn||null,propertyType:form.category==='MarketListing'?form.propertyType:null,askingPricePerSqFt:form.category==='MarketListing'?Number(form.askingPricePerSqFt):null,listingAreaSqFt:form.category==='MarketListing'?Number(form.listingAreaSqFt):null};await api('/api/admin/evidence/'+(editing||''),{method:editing?'PUT':'POST',body:payload,token});setNotice('Evidence saved. New reports will use the updated record.');setForm(newEvidence);setEditing(null);await load()}catch(e){setError(e.message)}finally{setBusy(false)}}
  return <><div className="page-heading"><div><h1>Evidence library</h1><p>Maintain reviewed public source records. Do not add unsupported claims or personal data.</p></div></div><section className="panel admin-form"><h2>{editing?'Edit evidence':'Add evidence'}</h2><form onSubmit={save}><div className="two"><Field label="Title"><input required value={form.title} onChange={e=>change('title',e.target.value)} maxLength={180}/></Field><Field label="Locality"><input required value={form.area} onChange={e=>change('area',e.target.value)} maxLength={220}/></Field></div><div className="three"><Field label="Category"><Select value={form.category} onChange={v=>{change('category',v);if(v==='MarketListing')change('status','Advertised')}} options={categories}/></Field><Field label="Status"><Select value={form.status} onChange={v=>change('status',v)} options={states}/></Field><Field label="Source type"><Select value={form.sourceType} onChange={v=>change('sourceType',v)} options={sourceTypes}/></Field></div><Field label="Summary"><textarea required maxLength={1400} rows={3} value={form.summary} onChange={e=>change('summary',e.target.value)}/></Field><div className="two"><Field label="Source name"><input required value={form.sourceName} onChange={e=>change('sourceName',e.target.value)}/></Field><Field label="Source HTTPS URL"><input type="url" required value={form.sourceUrl} onChange={e=>change('sourceUrl',e.target.value)}/></Field></div><div className="three"><Field label="Latitude"><input type="number" step="any" required value={form.latitude} onChange={e=>change('latitude',e.target.value)}/></Field><Field label="Longitude"><input type="number" step="any" required value={form.longitude} onChange={e=>change('longitude',e.target.value)}/></Field><Field label="Location precision"><Select value={form.locationPrecision} onChange={v=>change('locationPrecision',v)} options={['Area','Exact']}/></Field></div><div className="two"><Field label="Published date (optional)"><input type="date" value={form.publishedOn} onChange={e=>change('publishedOn',e.target.value)}/></Field><Field label="Reviewed date"><input type="date" required value={form.checkedOn} onChange={e=>change('checkedOn',e.target.value)}/></Field></div>{form.category==='MarketListing'&&<div className="three"><Field label="Listing type"><Select value={form.propertyType} onChange={v=>change('propertyType',v)} options={propertyTypes} labels={typeLabel}/></Field><Field label="Asking rate (₹/sq.ft.)"><input required min="1" type="number" value={form.askingPricePerSqFt} onChange={e=>change('askingPricePerSqFt',e.target.value)}/></Field><Field label="Listing size"><input required type="number" min="1" value={form.listingAreaSqFt} onChange={e=>change('listingAreaSqFt',e.target.value)}/></Field></div>}<label className="check-line"><input type="checkbox" checked={form.active} onChange={e=>change('active',e.target.checked)}/>Include in new reports</label><div className="button-row"><button className="button primary" disabled={busy}>{busy?'Saving…':'Save evidence'}</button>{editing&&<button type="button" className="button secondary" onClick={()=>{setEditing(null);setForm(newEvidence)}}>Cancel</button>}</div></form><Notice kind="error">{error}</Notice><Notice>{notice}</Notice></section><section className="panel admin-table"><h2>Reviewed records</h2><div className="table-scroll"><table><thead><tr><th>Title</th><th>Status</th><th>Source</th><th>Active</th><th>Action</th></tr></thead><tbody>{rows.map(x=><tr key={x.id}><td>{x.title}</td><td><Status value={x.status}/></td><td>{x.sourceName}</td><td>{x.active?'Yes':'No'}</td><td><button className="button secondary small" onClick={()=>edit(x)}>Edit</button></td></tr>)}</tbody></table></div><div className="button-row"><button className="button secondary small" disabled={page===1} onClick={()=>setPage(p=>p-1)}>Previous</button><span>Page {page}</span><button className="button secondary small" disabled={rows.length<50} onClick={()=>setPage(p=>p+1)}>Next</button></div></section></>
}
export default App
